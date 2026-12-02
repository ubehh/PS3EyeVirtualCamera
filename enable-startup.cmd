@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0enable-startup.ps1"
if errorlevel 1 exit /b 1
