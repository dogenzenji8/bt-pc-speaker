# BT PC Speaker

A Windows tray app that makes this PC an always-available Bluetooth speaker for paired phones.

## Install or upgrade

Needs the .NET 10 SDK and Windows 10 2004 or later. From Git Bash:

    ./install.sh

This installs to `%LOCALAPPDATA%\Programs\BtPcSpeaker`, starts the app, and registers it to start at login
(`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`).

## Use

Turn **Audio** on for the PC in the phone's Bluetooth settings. The tray icon is grey when ready and green when connected.
Phones may pause the player when Audio is turned off; press play to resume.

Close other Bluetooth receiver apps, such as Bluetooth Audio Receiver, while this one is running.

## How it works

- `AudioPlaybackConnection.StartAsync` arms each paired phone once. It stays armed across disconnects.
- The phone opens and closes the audio itself, and `StateChanged` reports both. `OpenAsync` is never called.
- `Opened` means connected, not audible: a paused player is also `Opened`.
- Stop the app with **Exit** or `BtPcSpeaker.exe --exit`. After a forced kill, the next connection can be silent until
  Audio is switched off and on again.

The log is `bt-pc-speaker.log` next to the installed exe. It restarts with each launch.

`probe/` holds a diagnostic that logs connection events and sound levels: `probe/build.sh`, then `probe/probe.exe 60`.
