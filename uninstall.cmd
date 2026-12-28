@echo off
rem Closes the app, stops it starting at login, and deletes its installed files.
setlocal
set "DIR=%LOCALAPPDATA%\Programs\BtPcSpeaker"
set "EXE=%DIR%\BtPcSpeaker.exe"

if exist "%EXE%" start "" /wait "%EXE%" --exit
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v BtPcSpeaker /f >nul 2>nul
if exist "%DIR%" rmdir /s /q "%DIR%"

if exist "%DIR%" (
    echo Could not delete everything in "%DIR%". Close anything using it and run this again.
    pause
    exit /b 1
)
echo Uninstalled.
exit /b 0
