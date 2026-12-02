$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$cameraApp = Join-Path $projectRoot 'artifacts\app\PS3EyeVirtualCamera.exe'
if (-not (Test-Path -LiteralPath $cameraApp -PathType Leaf)) {
    throw 'Camera app not found. Run build.cmd first.'
}

$launcher = Join-Path $projectRoot 'run-camera-hidden.vbs'
$startupDirectory = [Environment]::GetFolderPath([Environment+SpecialFolder]::Startup)
$shortcutPath = Join-Path $startupDirectory 'PS3 Eye Virtual Camera.lnk'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = Join-Path $env:SystemRoot 'System32\wscript.exe'
$shortcut.Arguments = '"' + $launcher + '"'
$shortcut.WorkingDirectory = $projectRoot
$shortcut.WindowStyle = 1
$shortcut.Description = 'Start the PS3 Eye virtual camera when you sign in'
$shortcut.Save()

Write-Output "Enabled camera startup: $shortcutPath"
