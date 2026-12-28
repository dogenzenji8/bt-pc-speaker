@echo off
rem Builds the app, installs it for the current user, registers it to start at login, and starts it.
rem Run it again to upgrade.
setlocal
set "DIR=%LOCALAPPDATA%\Programs\BtPcSpeaker"
set "EXE=%DIR%\BtPcSpeaker.exe"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo The .NET 10 SDK is required. Get it from https://dotnet.microsoft.com/download
    goto :failed
)

if exist "%EXE%" start "" /wait "%EXE%" --exit

dotnet publish "%~dp0src\BtPcSpeaker.csproj" -c Release -o "%DIR%" --nologo -v quiet
if errorlevel 1 goto :failed

reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v BtPcSpeaker /t REG_SZ /d "\"%EXE%\"" /f >nul
if errorlevel 1 goto :failed

start "" "%EXE%"
echo Installed to "%DIR%" and running. Look for the icon near the clock.
exit /b 0

:failed
echo Installation failed.
pause
exit /b 1
