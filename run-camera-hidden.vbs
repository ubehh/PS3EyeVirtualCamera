Set shell = CreateObject("WScript.Shell")
Set fileSystem = CreateObject("Scripting.FileSystemObject")

projectRoot = fileSystem.GetParentFolderName(WScript.ScriptFullName)
cameraApp = fileSystem.BuildPath(projectRoot, "artifacts\app\PS3EyeVirtualCamera.exe")

If Not fileSystem.FileExists(cameraApp) Then
    shell.Popup "Camera app not found. Run build.cmd first.", 0, "PS3 Eye Virtual Camera", 16
    WScript.Quit 1
End If

shell.CurrentDirectory = projectRoot
shell.Run """" & cameraApp & """", 0, False
