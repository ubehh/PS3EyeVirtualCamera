# PS3 Eye Virtual Camera

PS3 Eye Virtual Camera turns a USB-connected PlayStation 3 Eye camera into a
Windows virtual camera for applications such as the Windows Camera app,
Microsoft Teams, OBS, Discord, browsers, and any other application compatible
with Media Foundation.

OBS is not required. Windows receives the video through a standard Media
Foundation camera source.

## How it works

The project uses three components:

1. **32-bit producer**: captures video from the DirectShow filter registered
   by the CL-Eye driver.
2. **64-bit camera host**: loads the native Media Foundation source.
3. **64-bit Media Foundation source**: publishes the camera to Windows and
   shares frames with the producer.

Separate processes are required because the CL-Eye driver used by this project
exposes a 32-bit DirectShow filter, while Windows 11 loads the virtual camera
as a 64-bit Media Foundation source.

## Requirements

### Mandatory requirements

- Windows 11 build 22000 or newer.
- A PlayStation 3 Eye camera physically connected over USB.
- The [Code Laboratories CL-Eye](https://codelaboratories.com/products/eye/driver/)
  user-mode driver installed.
- The DirectShow device named `PS3Eye Camera` registered for 32-bit applications.
- Administrator permissions to register or remove the virtual camera.
- The producer must remain running while another application uses the camera.

### Requirements for building

- .NET SDK 10.
- Visual Studio 2022 with C++ build tools.
- A Windows 10/11-compatible Windows SDK.
- Visual C++ support for NativeAOT applications where applicable.

## Supported scenarios

| Situation | Result |
| --- | --- |
| PS3 Eye connected and CL-Eye driver installed | Capture may be available |
| Producer stopped | The virtual camera is unavailable |
| Producer running with no client application | Camera published, but not actively consumed |
| Camera opened by another application | Producer may lose access; close that application |
| 32-bit application selecting the camera | Compatible through Media Foundation |
| 64-bit application selecting the camera | Compatible through Media Foundation |
| Automatic startup enabled | Producer starts when you sign in |
| Automatic startup disabled | Producer must be started manually |
| Windows starts while the producer is stopped | The virtual camera does not appear |

## Installation

1. Install the CL-Eye driver and verify that **PS3Eye Camera** appears as a
   video device.
2. Open a console in the project folder.
3. Run:

   ```bat
   build.cmd
   ```

4. Run `install-camera.cmd` from a console with administrator permissions.
5. Run `run-camera.cmd`.
6. Select **PS3 Eye Virtual Camera** in your camera or video application.

To start the producer hidden in the background, run:

```bat
run-camera-hidden.vbs
```

## Normal operation

`run-camera.cmd` starts the producer and keeps a console open so that errors and
diagnostic messages remain visible.

`run-camera-hidden.vbs` starts the producer without showing a console window.

The tray icon represents the capture state:

- Green: the producer is receiving frames from the PS3 Eye.
- Red: the capture signal has been lost.
- No icon: the producer is not running.

A green icon means that the producer is receiving video. It does not indicate
that a particular application is currently using the virtual camera.

Right-click the tray icon and choose **Exit** to stop the producer.

## Automatic startup

To start the camera hidden at sign-in:

```bat
enable-startup.cmd
```

To remove the startup shortcut:

```bat
disable-startup.cmd
```

Automatic startup does not install or register the camera. Run
`install-camera.cmd` at least once before enabling it.

## Diagnostics

### List DirectShow devices

```bat
run-camera.cmd --list-devices
```

This lists video devices registered through DirectShow. If `PS3Eye Camera` is
missing, review the CL-Eye driver installation.

### Run the internal test

```bat
run-camera.cmd --self-test
```

This checks pixel conversion and frame orientation without requiring another
application to open the camera.

### If the camera does not appear

1. Confirm that you are running Windows 11.
2. Run `install-camera.cmd` as administrator.
3. Run `build.cmd` again if the source code or installation changed.
4. Check that `PS3Eye Camera` appears in `run-camera.cmd --list-devices`.
5. Close applications that may have exclusive access to the PS3 Eye.
6. Restart `run-camera.cmd`.
7. Restart the client application if it did not refresh its camera list.

### If the tray icon is red

1. Confirm that the PS3 Eye remains connected.
2. Check whether another program is exclusively holding the device.
3. Disconnect and reconnect the camera.
4. Restart the producer.

### If the image freezes or turns black

- Stop and completely close the producer.
- Check the state of the client application.
- Close OBS, Teams, Zoom, browsers, and other tools that might have opened the
  camera.
- Restart `run-camera.cmd`, then select the camera again.

## Uninstallation

To disable automatic startup:

```bat
disable-startup.cmd
```

Use **Exit** on the tray icon to stop the producer.

To remove the Media Foundation source registration, run as administrator:

```bat
uninstall-camera.cmd
```

This does not uninstall the CL-Eye driver or delete the project files.

## Architecture

```text
PS3 Eye
  -> 32-bit CL-Eye DirectShow filter
  -> PS3EyeVirtualCamera producer
  -> Shared memory
  -> 64-bit PS3EyeCameraHost
  -> 64-bit NativeAOT Media Foundation source
  -> Windows and applications
```

Frames are converted and shared using the protocol in `src/Shared`.

## Limitations

- This is a user-mode virtual camera, not a kernel-level UVC driver.
- The camera cannot replace the USB device when the producer is stopped.
- The original CL-Eye driver must remain installed.
- Another application may temporarily block access to the device.
- The project is designed for Windows 11; Windows 10 is not guaranteed.
- Resolution, frame rate, and available features depend on the CL-Eye filter
  and capture implementation.

## Source layout

```text
src/CameraHost/     64-bit COM host
src/MediaSource/    NativeAOT Media Foundation source
src/Producer/       DirectShow capture and 32-bit producer
src/Shared/         Shared-memory protocol and frame conversion
```

## Included components

The Media Foundation source and shared-frame protocol are derived from
[`bj-rn/VL.Video.VirtualCamera`](https://github.com/bj-rn/VL.Video.VirtualCamera),
licensed under MIT. Copyright and license text are preserved in
`third_party/VL.Video.VirtualCamera/LICENSE`.

This project uses its own COM class ID, shared-memory names, and visible camera
name.

The capture producer uses `DirectShowLib.Net` under LGPL-2.1; its license is in
`third_party/DirectShowLib.Net/LICENSE.txt`.
