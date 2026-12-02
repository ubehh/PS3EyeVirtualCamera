#nullable enable
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Windows.Win32.Media.MediaFoundation;

using static Windows.Win32.PInvoke;

namespace VL.Video.VirtualCamera.MF
{
    [SupportedOSPlatform("windows10.0.22000")]
    internal sealed class VirtualCameraHost : IDisposable
    {
        private IMFVirtualCamera? camera;

        private VirtualCameraHost(IMFVirtualCamera camera)
        {
            this.camera = camera;
        }

        public static VirtualCameraHost Create(string friendlyName)
        {
            IMFVirtualCamera camera;
            MFCreateVirtualCamera(
                MFVirtualCameraType.MFVirtualCameraType_SoftwareCameraSource,
                MFVirtualCameraLifetime.MFVirtualCameraLifetime_Session,
                MFVirtualCameraAccess.MFVirtualCameraAccess_CurrentUser,
                friendlyName,
                $"{{{VCamProtocol.SourceClsid}}}",
                categories: default,
                out camera).ThrowOnFailure();

            var host = new VirtualCameraHost(camera);
            try
            {
                camera.Start(null);
                return host;
            }
            catch
            {
                host.Dispose();
                throw;
            }
        }

        public void Dispose()
        {
            var camera = this.camera;
            if (camera is null)
                return;
            this.camera = null;

            try
            {
                camera.Remove();
            }
            catch (COMException exception)
            {
                Console.Error.WriteLine($"Could not remove the virtual camera cleanly: {exception.Message}");
            }
            finally
            {
                Marshal.ReleaseComObject(camera);
            }
        }
    }
}
#nullable restore
