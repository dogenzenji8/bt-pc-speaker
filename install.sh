#!/usr/bin/env bash
# Builds the app, installs it for the current user, registers it to start at login, and starts it.
# Run it again to upgrade.
set -euo pipefail
cd "$(dirname "$0")"
dir="$(cygpath -u "$LOCALAPPDATA")/Programs/BtPcSpeaker"
exe="$dir/BtPcSpeaker.exe"

if [ -f "$exe" ]; then "$exe" --exit; fi
dotnet publish src/BtPcSpeaker.csproj -c Release -o "$(cygpath -w "$dir")" --nologo -v quiet
MSYS2_ARG_CONV_EXCL='*' reg.exe add 'HKCU\Software\Microsoft\Windows\CurrentVersion\Run' /v BtPcSpeaker /t REG_SZ /d "\"$(cygpath -w "$exe")\"" /f
cmd.exe //c start "" "$(cygpath -w "$exe")"
echo "Installed to $dir and running."
