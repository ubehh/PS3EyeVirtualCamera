using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Windows.Forms;
using DirectShowLib;
using VL.Video.VirtualCamera;

namespace PS3EyeVirtualCamera;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--self-test", StringComparer.OrdinalIgnoreCase))
            {
                FrameConversion.RunSelfTest();
                Console.WriteLine("Frame conversion self-test passed.");
                return 0;
            }

            using var capture = new Ps3EyeCapture();
            if (args.Contains("--list-devices", StringComparer.OrdinalIgnoreCase))
            {
                capture.ListDevices();
                return 0;
            }

            capture.Start();
            Console.WriteLine("PS3 Eye Virtual Camera is running. Use the tray icon to check status or exit.");

            var stopRequested = 0;
            ConsoleCancelEventHandler cancelHandler = (_, eventArgs) =>
            {
                eventArgs.Cancel = true;
                Interlocked.Exchange(ref stopRequested, 1);
            };
            Console.CancelKeyPress += cancelHandler;

            _ = Task.Run(() =>
            {
                if (Console.ReadLine() is not null)
                    Interlocked.Exchange(ref stopRequested, 1);
            });

            using var tray = new CameraTrayApplicationContext(
                () => capture.HasRecentFrame,
                () => Volatile.Read(ref stopRequested) != 0);
            Application.Run(tray);
            Console.CancelKeyPress -= cancelHandler;
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            if (!args.Contains("--self-test", StringComparer.OrdinalIgnoreCase) &&
                !args.Contains("--list-devices", StringComparer.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    exception.Message,
                    "PS3 Eye Virtual Camera",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            return 1;
        }
    }

    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    private sealed class Ps3EyeCapture : ISampleGrabberCB, IDisposable
    {
        private readonly object callbackLock = new();
        private IGraphBuilder? graph;
        private ICaptureGraphBuilder2? captureGraph;
        private IBaseFilter? sourceFilter;
        private IBaseFilter? sampleGrabberFilter;
        private IBaseFilter? nullRenderer;
        private ISampleGrabber? sampleGrabber;
        private IMediaControl? mediaControl;
        private Process? cameraHost;
        private VCamRingBufferWriter? writer;
        private int frameWidth;
        private int signedFrameHeight;
        private long lastFrameTick;

        public bool HasRecentFrame
        {
            get
            {
                var lastFrame = Interlocked.Read(ref lastFrameTick);
                return lastFrame != 0 && Environment.TickCount64 - lastFrame <= 1500;
            }
        }

        public void ListDevices()
        {
            foreach (var device in DsDevice.GetDevicesOfCat(FilterCategory.VideoInputDevice))
                Console.WriteLine($"{device.Name} ({device.DevicePath})");
        }

        public void Start()
        {
            BuildCaptureGraph();
            try
            {
                writer = VCamRingBufferWriter.Create(frameWidth, Math.Abs(signedFrameHeight), 60, 1);
                cameraHost = StartCameraHost();
                WaitForFrameSection();

                ThrowIfFailed(sampleGrabber!.SetCallback(this, 1));
                ThrowIfFailed(mediaControl!.Run());
                Console.WriteLine($"Capturing PS3 Eye at {frameWidth}x{Math.Abs(signedFrameHeight)}.");
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private void BuildCaptureGraph()
        {
            var devices = DsDevice.GetDevicesOfCat(FilterCategory.VideoInputDevice);
            var ps3Eye = devices.FirstOrDefault(device =>
                string.Equals(device.Name, "PS3Eye Camera", StringComparison.OrdinalIgnoreCase));
            if (ps3Eye is null)
            {
                var names = string.Join(", ", devices.Select(device => device.Name));
                foreach (var device in devices)
                    ReleaseComObject(device.Mon);
                throw new InvalidOperationException(
                    $"The DirectShow device 'PS3Eye Camera' was not found. Devices available: {names}");
            }

            graph = (IGraphBuilder)new FilterGraph();
            captureGraph = (ICaptureGraphBuilder2)new CaptureGraphBuilder2();
            ThrowIfFailed(captureGraph.SetFiltergraph(graph));
            var moniker = ps3Eye.Mon;
            try
            {
                var filterId = typeof(IBaseFilter).GUID;
                moniker.BindToObject(null!, null!, ref filterId, out var sourceObject);
                sourceFilter = (IBaseFilter)sourceObject;
                ThrowIfFailed(graph.AddFilter(sourceFilter, ps3Eye.Name));
            }
            finally
            {
                ReleaseComObject(moniker);
                foreach (var device in devices)
                {
                    if (!ReferenceEquals(device, ps3Eye))
                        ReleaseComObject(device.Mon);
                }
            }

            sampleGrabber = (ISampleGrabber)new SampleGrabber();
            sampleGrabberFilter = (IBaseFilter)sampleGrabber;
            ThrowIfFailed(graph.AddFilter(sampleGrabberFilter, "PS3 Eye frame grabber"));

            var requestedType = new AMMediaType
            {
                majorType = MediaType.Video,
                subType = MediaSubType.RGB32,
                formatType = FormatType.VideoInfo
            };
            try
            {
                ThrowIfFailed(sampleGrabber.SetMediaType(requestedType));
            }
            finally
            {
                DsUtils.FreeAMMediaType(requestedType);
            }

            nullRenderer = (IBaseFilter)new NullRenderer();
            ThrowIfFailed(graph.AddFilter(nullRenderer, "PS3 Eye virtual camera sink"));
            ThrowIfFailed(captureGraph.RenderStream(
                PinCategory.Preview,
                MediaType.Video,
                sourceFilter!,
                sampleGrabberFilter!,
                nullRenderer!));

            var connectedType = new AMMediaType();
            try
            {
                ThrowIfFailed(sampleGrabber.GetConnectedMediaType(connectedType));
                if (connectedType.formatType != FormatType.VideoInfo || connectedType.formatPtr == IntPtr.Zero)
                    throw new InvalidOperationException("The PS3 Eye did not negotiate a VideoInfo stream.");

                var videoInfo = Marshal.PtrToStructure<VideoInfoHeader>(connectedType.formatPtr)
                    ?? throw new InvalidOperationException("DirectShow returned an empty VideoInfo structure.");
                frameWidth = videoInfo.BmiHeader.Width;
                signedFrameHeight = videoInfo.BmiHeader.Height;
                if (frameWidth <= 0 || signedFrameHeight == 0 || videoInfo.BmiHeader.BitCount != 32)
                    throw new InvalidOperationException(
                        $"Unsupported PS3 Eye format: {frameWidth}x{signedFrameHeight}, " +
                        $"{videoInfo.BmiHeader.BitCount} bits per pixel.");
            }
            finally
            {
                DsUtils.FreeAMMediaType(connectedType);
            }

            mediaControl = (IMediaControl)graph;
        }

        private static Process StartCameraHost()
        {
            var hostPath = Path.Combine(AppContext.BaseDirectory, "camera-host", "PS3EyeCameraHost.exe");
            if (!File.Exists(hostPath))
                throw new FileNotFoundException(
                    "The 64-bit virtual camera host is missing. Run build.cmd to publish all components.",
                    hostPath);

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = hostPath,
                    WorkingDirectory = Path.GetDirectoryName(hostPath)!,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };
            process.OutputDataReceived += (_, eventArgs) =>
            {
                if (eventArgs.Data is not null)
                    Console.WriteLine($"[Camera host] {eventArgs.Data}");
            };
            process.ErrorDataReceived += (_, eventArgs) =>
            {
                if (eventArgs.Data is not null)
                    Console.Error.WriteLine($"[Camera host] {eventArgs.Data}");
            };

            if (!process.Start())
            {
                process.Dispose();
                throw new InvalidOperationException("The 64-bit virtual camera host could not be started.");
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }

        private void WaitForFrameSection()
        {
            var deadline = Environment.TickCount64 + 15000;
            while (Environment.TickCount64 < deadline)
            {
                if (cameraHost!.HasExited)
                    throw new InvalidOperationException(
                        $"The 64-bit virtual camera host exited with code {cameraHost.ExitCode}.");
                if (writer!.TryAttachSection())
                    return;
                Thread.Sleep(100);
            }

            throw new TimeoutException(
                "Windows did not create the virtual camera frame section. " +
                "Check the media-source registration and Windows Camera Frame Server service.");
        }

        public int SampleCB(double sampleTime, IMediaSample sample) => 0;

        public unsafe int BufferCB(double sampleTime, IntPtr buffer, int bufferLength)
        {
            try
            {
                lock (callbackLock)
                {
                    if (writer is null || buffer == IntPtr.Zero)
                        return 0;

                    var requiredLength = checked(frameWidth * Math.Abs(signedFrameHeight) * 4);
                    if (bufferLength < requiredLength)
                        throw new InvalidDataException(
                            $"DirectShow returned {bufferLength} bytes; expected at least {requiredLength}.");

                    var destination = writer.BeginWriteSlot();
                    var source = new ReadOnlySpan<byte>(buffer.ToPointer(), requiredLength);
                    FrameConversion.CopyRgb32ToBgra32(
                        source,
                        destination,
                        frameWidth,
                        signedFrameHeight);
                    writer.EndWriteSlot();
                    Interlocked.Exchange(ref lastFrameTick, Environment.TickCount64);
                }

                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"PS3 Eye frame callback failed: {exception}");
                return Marshal.GetHRForException(exception);
            }
        }

        private static void ThrowIfFailed(int result) => Marshal.ThrowExceptionForHR(result);

        public void Dispose()
        {
            lock (callbackLock)
            {
                if (sampleGrabber is not null)
                    sampleGrabber.SetCallback(null, 0);
                if (mediaControl is not null)
                    mediaControl.Stop();

                StopCameraHost();
                writer?.Dispose();
                writer = null;

                ReleaseComObject(nullRenderer);
                ReleaseComObject(sampleGrabberFilter);
                ReleaseComObject(sourceFilter);
                ReleaseComObject(mediaControl);
                ReleaseComObject(captureGraph);
                ReleaseComObject(graph);
                ReleaseComObject(sampleGrabber);

                nullRenderer = null;
                sampleGrabberFilter = null;
                sourceFilter = null;
                mediaControl = null;
                captureGraph = null;
                graph = null;
                sampleGrabber = null;
            }
        }

        private void StopCameraHost()
        {
            var host = cameraHost;
            cameraHost = null;
            if (host is null)
                return;

            try
            {
                if (!host.HasExited)
                {
                    host.StandardInput.WriteLine();
                    host.StandardInput.Flush();
                    if (!host.WaitForExit(5000))
                    {
                        Console.Error.WriteLine("The virtual camera host did not stop cleanly; terminating it.");
                        host.Kill();
                        host.WaitForExit();
                    }
                }
            }
            finally
            {
                host.Dispose();
            }
        }

        private static void ReleaseComObject(object? value)
        {
            if (value is not null && Marshal.IsComObject(value))
                Marshal.FinalReleaseComObject(value);
        }
    }
}
