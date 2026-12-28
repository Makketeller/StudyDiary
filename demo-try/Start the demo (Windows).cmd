@echo off
if not exist "%~dp0files\start.ps1" (
  echo Please unpack the whole zip first: right-click it and choose "Extract All".
  pause
  exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0files\start.ps1" "%~1"
if errorlevel 1 pause
