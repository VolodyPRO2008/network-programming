@echo off
setlocal
cd /d "%~dp0"

set "LAUNCHER=..\..\Launcher\bin\Debug\Launcher.exe"

if not exist "%LAUNCHER%" (
  call "..\..\Build.bat"
  if errorlevel 1 (
    echo.
    echo Build failed.
    pause
    exit /b 1
  )
)

if not exist "%LAUNCHER%" (
  echo Launcher.exe not found after build.
  pause
  exit /b 1
)

"%LAUNCHER%" 15
exit /b 0
