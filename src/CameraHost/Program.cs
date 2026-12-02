using System.Runtime.InteropServices;
using VL.Video.VirtualCamera;
using VL.Video.VirtualCamera.MF;

namespace PS3EyeCameraHost;

internal static class Program
{
    private const int MfVersion = 0x00020070;

    private static int Main()
    {
        var mediaFoundationStarted = false;
        try
        {
            Marshal.ThrowExceptionForHR(MFStartup(MfVersion, 0));
            mediaFoundationStarted = true;

            using var camera = VirtualCameraHost.Create(VCamProtocol.DefaultFriendlyName);
            Console.WriteLine("Virtual camera host started. Waiting for the capture producer.");
            Console.ReadLine();
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            if (mediaFoundationStarted)
            {
                var result = MFShutdown();
                if (result < 0)
                    Console.Error.WriteLine($"MFShutdown failed with HRESULT 0x{result:X8}.");
            }
        }
    }

    [DllImport("mfplat.dll", ExactSpelling = true)]
    private static extern int MFStartup(int version, int flags);

    [DllImport("mfplat.dll", ExactSpelling = true)]
    private static extern int MFShutdown();
}
