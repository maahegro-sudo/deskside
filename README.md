# Deskside

Camera, sound and device controls for Windows. Made by Hegro.

- Webcam quality, lens and picture settings, with a reset
- Filters and live effects, drag to pan, zoom and face tracking
- "Deskside Camera", which shows the result in Discord and other apps
- Volume and microphone test, plus battery level for some Logitech devices
- Full size and compact windows

## Install

Download `Deskside-Setup-<version>.exe` from [the latest release](../../releases/latest) and run it. It installs for your account only and needs no admin password. After that, Deskside updates itself. You can turn that off in Settings. Your settings carry over between updates.

## Build

Run `.\build.ps1` in PowerShell. It uses the C# compiler that comes with Windows and downloads nothing.

## Release

Push to `main`. GitHub builds the installer, checks that every page opens and publishes it with the next version number. Installed copies then update themselves. To change the first two numbers of the version, edit `src/Look.cs`.
