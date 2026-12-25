# Deskside

**A free webcam studio and device control app for Windows.** Add live effects and filters, zoom, follow your face, and use the result in Discord, OBS and other apps. Control your microphones and speakers from the same window.

Made by Claude, prompted by Hegro.

**[Download the latest version](../../releases/latest)** · [Set it up](#set-it-up) · [Use it in Discord or OBS](#use-it-in-discord-obs-and-other-apps) · [Questions](#questions)

![Deskside showing a webcam picture with a Santa hat, garland and snow](docs/main.png)

*The person in these pictures is a drawing, and the device names are examples.*

## Works with

- **Cameras:** most USB and built-in webcams that Windows recognizes. The lens and picture controls you see depend on what your camera supports.
- **Apps:** Discord, OBS and most other Windows programs that let you pick a camera. They see a camera named **Deskside Camera**.
- **Windows:** 64-bit Windows 10 or 11.

## Features

### Camera

- Pick the resolution and frame rate, up to 1080p and 60 frames a second if your camera offers it
- Zoom in, then drag the picture to move around
- **Follow my face** keeps you in the middle as you move
- **Lock the zoom** keeps the same zoom while following you, even when you move far away
- Focus, exposure, brightness, contrast, white balance and more, with a reset button
- Save your favorite settings as looks, take photos, and open the picture in its own window

![Preview, face tracking, zoom lock and quality settings](docs/camera.png)

### Effects

Turn on as many of the 41 lasting effects as you like together. Santa hat, Reindeer and Crown follow your head.

![The effects card, sorted into Christmas, Nature, Light, Fun and Picture styles](docs/effects.png)

**Christmas**

![Christmas lights, Garland, Hanging baubles, Santa's sleigh, Santa hat, Reindeer, Frosted window and Snow](docs/effects-christmas.png)

**Nature**

![Rain, Falling leaves, Cherry blossom, Butterflies, Fireflies, Underwater, Aurora and Drifting fog](docs/effects-nature.png)

**Light**

![Bokeh lights, Sparkles, Embers, Light leaks, Disco lights, Neon frame and Starfield](docs/effects-light.png)

**Fun**

![Floating hearts, Music notes, Crown and Code rain](docs/effects-fun.png)

<details>
<summary><b>Picture styles</b></summary>

![Ghost trails, Neon edges, Ripple, Kaleidoscope, Mirror halves, Fisheye, Glitch, Old TV, VHS tape, Hologram, Pencil sketch, Comic dots, Thermal and Night vision](docs/effects-picture-styles.png)

</details>

**Special effects** play once when you press them. The first nine can have shortcuts, Ctrl+Alt+1 to 9, that work from any app.

![Confetti, Hearts, Fireworks, Bubbles, Snowball, Gifts, Balloons, Party poppers, Spotlight, Shooting stars, Gold coins and Rose petals](docs/effects-bursts.png)

### Filters

Nine everyday filters and eight Christmas ones. You can also mix your own and save it.

![All the filters side by side](docs/filters.png)

### Sound and devices

- Volume and mute for every microphone and speaker, and which one Windows uses
- Microphone test and level meter
- Ctrl+Alt+M mutes your microphone from any app
- Battery level for some Logitech mice and keyboards

### Runs in the background

- Closing the window hides Deskside by the clock on the taskbar, and your camera keeps running for other apps. Click the icon to open it, or right-click it to quit.
- It checks for updates every 5 minutes, shows a Windows notification, then closes, installs and opens again. It waits while your camera is on.
- A What's new pop-up shows what changed after an update.
- Your settings are remembered. You can change all of this in Settings.

| Compact mode | What's new |
| --- | --- |
| ![Compact mode](docs/compact.png) | ![The What's new pop-up](docs/whats-new.png) |

## Set it up

1. Open [the latest release](../../releases/latest) and download `Deskside-Setup-<version>.exe`.
2. Run it. It installs for your account only and needs no admin password.
3. Windows may say it protected your PC, because the installer isn't signed. If you're happy to go on, choose **More info**, then **Run anyway**.
4. Open Deskside, pick your camera on the left and press **Turn on preview**.
5. Choose filters and effects.

After that, Deskside updates itself.

## Use it in Discord, OBS and other apps

First, turn on **Use in Discord, OBS and other apps** under the preview, and leave the preview on. You can close the window.

**Discord**

1. Open **User Settings**, then **Voice & Video**.
2. Under **Camera**, pick **Deskside Camera**.

**OBS**

1. Under **Sources**, press **+** and choose **Video Capture Device**.
2. Give it a name and press **OK**.
3. Under **Device**, pick **Deskside Camera**.

**Other apps:** pick **Deskside Camera** in their camera settings.

If it isn't listed, close that app completely and open it again.

## Questions

**Where did the window go?** Look for the Deskside icon by the clock. Windows 11 may keep it behind the **^** arrow. Starting Deskside again also brings the window back.

**The other app says the camera is in use.** Most webcams work in one app at a time. Pick Deskside Camera there instead of the webcam itself.

**Effects don't show in my call.** The app is probably using the webcam directly. Pick Deskside Camera, and check that the preview is on.

**The picture is slow.** Webcams often slow down in dim light. Try more light, 720p or fewer effects.

**Is my picture sent anywhere?** Not by Deskside. Faces are found on your PC. Deskside only goes online for updates and their release notes.

**How do I remove it?** In Windows, open **Settings**, then **Apps**, find Deskside and choose **Uninstall**.

## For developers

**Build:** run `.\build.ps1` in PowerShell. It uses the C# compiler that comes with Windows and downloads nothing.

**Release:** push to `main`. GitHub builds the installer, checks that every page opens and publishes it with the next version number. Installed copies then update themselves. The commit message becomes the What's new text. To change the first two numbers of the version, edit `src/Look.cs`.
