@echo off
setlocal
cd /d "%~dp0"

net session >nul 2>&1
if errorlevel 1 (
    echo Run this script as administrator.
    exit /b 1
)

set "DLL=artifacts\media\PS3Eye.VirtualCamera.MediaSource.dll"
if not exist "%DLL%" (
    echo Media source DLL not found. Run build.cmd first.
    exit /b 1
)

set "MEDIA_TARGET=%ProgramData%\PS3EyeVirtualCamera\MediaSource"
set "DATA_TARGET=%ProgramData%\PS3EyeVirtualCamera\Data"
if not exist "%MEDIA_TARGET%" mkdir "%MEDIA_TARGET%"
if not exist "%DATA_TARGET%" mkdir "%DATA_TARGET%"
copy /y "%DLL%" "%MEDIA_TARGET%\PS3Eye.VirtualCamera.MediaSource.dll" >nul
if errorlevel 1 exit /b 1
icacls "%MEDIA_TARGET%" /grant *S-1-1-0:(OI)(CI)RX >nul
if errorlevel 1 exit /b 1
icacls "%DATA_TARGET%" /grant *S-1-5-11:(OI)(CI)M >nul
if errorlevel 1 exit /b 1

"%SystemRoot%\System32\regsvr32.exe" /s "%MEDIA_TARGET%\PS3Eye.VirtualCamera.MediaSource.dll"
if errorlevel 1 exit /b 1

echo Registered PS3 Eye Virtual Camera media source.
