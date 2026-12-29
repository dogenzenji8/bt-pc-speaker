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
| ![Grey icon](docs/ready.png) | Ready, or no phone available. Hover over the icon for details. |
| ![Green icon](docs/connected.png) | Connected |

Phones may pause the player when Audio is turned off; press play to resume.

Close other Bluetooth receiver apps, such as Bluetooth Audio Receiver, while this one is running.

## How it works

- `AudioPlaybackConnection.StartAsync` arms each paired phone once. It stays armed across disconnects.
- The app re-arms when the PC wakes from sleep, because waking restarts the Bluetooth link.
- The phone opens and closes the audio itself, and `StateChanged` reports both. `OpenAsync` is never called.
- `Opened` means connected, not audible: a paused player is also `Opened`.
- Stop the app with **Exit** or `BtPcSpeaker.exe --exit`. After the app restarts, the first connection can
  be silent until Audio is switched off and on again.

The log is `bt-pc-speaker.log` next to the installed exe. It restarts with each launch.

## Development

    dotnet test tests

The rules for arming, releasing and re-arming phones are in `src/PhoneManager.cs` and are tested with a fake connection,
so no phone is needed. The tests do not cover Bluetooth, sound or the tray icon; check those with a real phone.

GitHub Actions builds and tests every pull request and every push to `main`.

## License

Copyright (C) 2026 dogenzenji8

This program is free software, licensed under the [GNU General Public License v3.0](LICENSE).
It comes with no warranty.

The tray icon is the "speaker" symbol from Google's [Material Symbols](https://github.com/google/material-design-icons),
recoloured and slightly enlarged, under the [Apache License 2.0](src/icons/LICENSE.txt).
