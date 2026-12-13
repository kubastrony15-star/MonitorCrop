# <img src="docs/logo.png" width="40" height="40" alt=""> MonitorCrop

**v0.1.0-beta** · Windows 11 x64 · [Polski](README.pl.md) · [FAQ](FAQ.md) · [Releases](https://github.com/kubastrony15-star/MonitorCrop/releases)

MonitorCrop is a small Windows utility for monitors with a damaged edge or corner. Instead of stretching the image or hiding part of the taskbar, it moves the desktop into a smaller, usable area of the existing display signal.

The project started with a damaged 240 Hz AOC monitor. After cropping 322 columns on the left, its remaining 1598 × 1080 pixels became a usable desktop without changing the 1920 × 1080 signal or refresh rate.

![MonitorCrop configured for a damaged left edge](docs/monitorcrop-en.png)

- Set a margin on any of the four edges.
- Keep the original signal timing and use 1:1 pixel mapping where the driver supports it.
- Save frequently used resolutions and offsets as shortcuts.
- Test changes before saving them, with automatic rollback.
- English and Polish interface.

## Download and requirements

Get the Windows x64 ZIP and `SHA256SUMS.txt` from [Releases](https://github.com/kubastrony15-star/MonitorCrop/releases). Verify the ZIP's SHA-256, extract it and run `MonitorCrop.exe`. No installation or administrator access is normally needed. This beta is unsigned; the matching source code is included.

Requires Windows 11 x64, .NET Framework 4.8 or later and a local desktop session. With multiple monitors, use **Extend**, not Duplicate. The graphics driver must support the requested desktop size and virtual desktop image.

## Fit the desktop

1. Save your work and keep another way to reach Windows available, especially if you only have one display.
2. Select the damaged monitor and enter the margins in physical pixels. Check the preview and click **Validate**.
3. Click **Test**. Check the actual screen, including the edges, pointer, taskbar and image proportions. Test does not save the layout.
4. If the result is right, choose **Apply**, then **Keep changes** before the countdown expires.

The trial uses a 15-second deadline, starting just before the mode change. Verification takes part of that time. A separate process attempts to restore the previous layout if you do not confirm, close the app or the geometry changes. Press **Esc** while the app has focus or click **Revert now** to cancel sooner. Changing the primary monitor requires extra confirmation.

For an example like the AOC above, set Left = 322 and the other margins to zero. Alternatively, use **+ New shortcut**, enter 1598 × 1080 and choose **Top right** (X = 322, Y = 0). There are three shortcut slots for each signal size; use **•••** to edit or delete them. A shortcut loads and validates the settings, but does not apply them automatically. New installations start with empty slots.

## Missing resolution or error 31

Some drivers do not expose arbitrary desktop sizes. If the exact size is missing, [Scaled Resolution Editor (SRE) by ToastyX](https://www.monitortests.com/forum/Thread-Scaled-Resolution-Editor-SRE) may help. SRE is a separate utility that edits driver settings and may need administrator access.

1. Note the desktop size in MonitorCrop, save your work and close the app after any trial finishes.
2. Open SRE, select the GPU driving the monitor and export a backup of the existing list.
3. Add the exact desktop width and height without removing existing entries or changing the physical signal timing.
4. Save, restart Windows and validate the new size in MonitorCrop.

To undo this, import the backup or use SRE's Default option and reboot. Driver updates may reset the list. MonitorCrop does not install SRE or edit its settings.

Error 31 is generic: even a listed resolution may fail validation. See Diagnostics for the API error instead of forcing a rejected mode. SRE's author lists AMD/ATI and NVIDIA, not Intel; that is not a MonitorCrop compatibility list.

## Recover the picture

- If the image disappears during a trial, leave the monitor connected and do not confirm. Wait for rollback or press Esc if the app has focus.
- If the trial was interrupted, reconnect the same displays and reopen MonitorCrop under the same Windows account and session, or run `MonitorCrop.exe --recover`.
- After a saved change, use **Reset**, check the picture and confirm the restored configuration. Reset needs the original backup saved on that account before the first confirmed crop. It removes that backup after successful confirmation.
- If recovery fails, use another display or [Windows Startup Settings](https://support.microsoft.com/en-us/windows/experience/startup-boot/windows-startup-settings) to reach low-resolution video or Safe Mode. Undo any SRE changes separately.

A busy countdown file does not stop the worker's own deadline. An unreadable confirmation cannot authorize a save. Rollback is not a hard real-time guarantee if Windows, the display driver or the recovery process stops responding.

To remove MonitorCrop, reset any saved crop and disable optional startup before deleting the program. Keep the local backup until the image is restored.

## Tested hardware and limits

Tested on one Windows 11 x64 PC (build 26300, Radeon RX 7600 XT, driver 32.0.32029.2010) with two extended displays.

| Display | Result |
| --- | --- |
| AOC C27G2ZE (27G2G8), HDMI, 1920 × 1080 @ 240 Hz | 1598 × 1080 at X = 322, Y = 0, 1:1, after adding the desktop size with SRE. |
| AOC G2490W1G4, DisplayPort, 1920 × 1080 @ 144 Hz | Unchanged during the crop. Cropping this display was not tested. |

Manual beta tests on 13 December 2026 confirmed that the crop survived a Windows restart, monitor power disconnection and sign-in to another local account without opening MonitorCrop. The 15-second rollback and Reset also worked. The prototype's borderless D3D11 test showed all four edges and correct proportions.

These are results for one setup. Other GPUs, displays and single-monitor operation have not been verified on hardware. NVIDIA testing is planned; Intel is untested. Rotated and cloned displays are unsupported, as are layouts that require moving another monitor.

**Use borderless fullscreen in games.** Exclusive DXGI fullscreen removed the offset and stretched the image in testing; the crop did not return automatically on exit. Revalidate and apply the shortcut if needed.

## Build from source

In 64-bit PowerShell, from the project directory:

```powershell
.\build.ps1
.\test.ps1
.\bin\x64\MonitorCrop.exe
```

Uses the Windows .NET Framework C# compiler, WinForms and System.Drawing. No packages are downloaded. See [FAQ](FAQ.md#how-do-i-run-the-tests-or-build-a-release) for repeat tests, UI checks, release archives and optional startup.

## Privacy and license

No telemetry or automatic updater. Only the SRE link opens a browser. Settings, trial logs, backups and shortcuts live in `%LOCALAPPDATA%\MonitorCrop` and are specific to each Windows user. Backups contain device paths; do not share that directory. Review diagnostic logs and screenshots before posting.

Copyright © 2026 MonitorCrop contributors. [GNU GPL-3.0-only](LICENSE), without warranty. See [code origin and license review](PROVENANCE.md).
