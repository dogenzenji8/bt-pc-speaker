# BT PC Speaker

A Windows tray app that makes this PC an always-available Bluetooth speaker for paired phones.

Tested with one phone, a Samsung Galaxy S26+, on Windows 11.

## Install or upgrade

Needs Windows 10 2004 or later and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

Download or clone this repository, then double-click `install.cmd` or run it from a terminal:

    .\install.cmd

This installs to `%LOCALAPPDATA%\Programs\BtPcSpeaker`, starts the app, and registers it to start at login
(`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`).

## Uninstall

Double-click `uninstall.cmd` or run it from a terminal:

    .\uninstall.cmd

This closes the app, removes it from login startup, and deletes its installed files.

## Use

Pair the phone with the PC, then turn **Audio** on for the PC in the phone's Bluetooth settings.

| Tray icon | Meaning |
|---|---|
| Grey | Ready, or no phone available. Hover over the icon for details. |
| Green | Connected |

Phones may pause the player when Audio is turned off; press play to resume.

Close other Bluetooth receiver apps, such as Bluetooth Audio Receiver, while this one is running.

## How it works

- `AudioPlaybackConnection.StartAsync` arms each paired phone once. It stays armed across disconnects.
- The phone opens and closes the audio itself, and `StateChanged` reports both. `OpenAsync` is never called.
- `Opened` means connected, not audible: a paused player is also `Opened`.
- Stop the app with **Exit** or `BtPcSpeaker.exe --exit`. After a forced kill, the next connection can be silent until
  Audio is switched off and on again.

The log is `bt-pc-speaker.log` next to the installed exe. It restarts with each launch.

`probe/` holds a diagnostic that logs connection events and sound levels. From Git Bash, run `probe/build.sh`, then `probe/probe.exe 60`.

## License

Copyright (C) 2026 dogenzenji8

This program is free software, licensed under the [GNU General Public License v3.0](LICENSE).
It comes with no warranty.
