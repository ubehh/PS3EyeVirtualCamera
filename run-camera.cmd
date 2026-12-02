@echo off
setlocal
cd /d "%~dp0"

if not exist "artifacts\app\PS3EyeVirtualCamera.exe" (
    echo Camera app not found. Run build.cmd first.
    exit /b 1
)

if "%~1"=="" (
    "%SystemRoot%\System32\wscript.exe" "%~dp0run-camera-hidden.vbs"
    exit /b %errorlevel%
)

"artifacts\app\PS3EyeVirtualCamera.exe" %*
