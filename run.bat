@echo off
setlocal

set "APP=%~dp0dist\ePet\ePet.exe"

if not exist "%APP%" (
    echo ePet.exe was not found:
    echo   %APP%
    echo.
    echo Build it first with:  build-pc.ps1 -SelfContained
    pause
    exit /b 1
)

tasklist /FI "IMAGENAME eq ePet.exe" 2>NUL | find /I "ePet.exe" >NUL
if not errorlevel 1 (
    echo ePet is already running. Use the ePet icon in the system tray.
    timeout /t 2 >NUL
    exit /b 0
)

start "" /D "%~dp0dist\ePet" "%APP%"
exit /b 0
