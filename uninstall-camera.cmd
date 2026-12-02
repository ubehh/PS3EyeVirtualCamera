@echo off
setlocal

net session >nul 2>&1
if errorlevel 1 (
    echo Run this script as administrator.
    exit /b 1
)

set "DLL=%ProgramData%\PS3EyeVirtualCamera\MediaSource\PS3Eye.VirtualCamera.MediaSource.dll"
if exist "%DLL%" (
    "%SystemRoot%\System32\regsvr32.exe" /s /u "%DLL%"
    if errorlevel 1 exit /b 1
    del /q "%DLL%"
)

echo Unregistered PS3 Eye Virtual Camera media source.
