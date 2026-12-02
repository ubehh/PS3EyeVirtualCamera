@echo off
setlocal
cd /d "%~dp0"

dotnet publish src\MediaSource\VL.Video.VCamSource.csproj -c Release -r win-x64 -o artifacts\media --nologo
if errorlevel 1 exit /b 1

dotnet publish src\CameraHost\CameraHost.csproj -c Release -r win-x64 -o artifacts\app\camera-host --nologo
if errorlevel 1 exit /b 1

dotnet publish src\Producer\PS3EyeVirtualCamera.csproj -c Release -r win-x86 -o artifacts\app --nologo
if errorlevel 1 exit /b 1

echo Build completed in artifacts\media and artifacts\app.
