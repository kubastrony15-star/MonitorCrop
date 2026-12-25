# <img src="docs/logo.png" width="40" height="40" alt=""> MonitorCrop

**Windows 11 x64** · [Download the latest beta](https://github.com/kubastrony15-star/MonitorCrop/releases/download/v0.1.0-beta/MonitorCrop-v0.1.0-beta-win-x64.zip) · [All releases and checksums](https://github.com/kubastrony15-star/MonitorCrop/releases) · [Polski](README.pl.md) · [FAQ](FAQ.md) · [Changelog](CHANGELOG.md)

MonitorCrop moves the Windows desktop away from a damaged edge of a monitor. Set the number of unusable pixels on each side. Windows then uses the smaller rectangle for the desktop, taskbar and mouse pointer. On supported drivers, each desktop pixel maps to one panel pixel at the original signal timing.

The first use case was a 240 Hz monitor with 322 damaged columns on the left. A **1598 × 1080** desktop placed at **X = 322, Y = 0** fits the entire remaining area of a **1920 × 1080** signal. The other monitor keeps its own resolution and refresh rate.

![MonitorCrop showing a 322-pixel left margin, a 1598 × 1080 desktop and one saved shortcut](docs/monitorcrop-en.png)

The shaded area is part of the preview. MonitorCrop changes the display configuration through the Windows Display Configuration API. There is no overlay or background service.

## Requirements

- Windows 11 x64, .NET Framework 4.8 or later and a local desktop session.
- A graphics driver that exposes a virtual desktop image and accepts the requested desktop size at the current signal timing.
- For multiple displays, choose **Extend** in Windows. The selected display must be unrotated and have its own source.

Hardware testing covers [one dual-monitor system](#tested-hardware-and-limits). Save your work before testing. A mode change can briefly blank a display or move windows. Keep another way to reach Windows available, especially on a single screen.

## Install

1. Download `MonitorCrop-v0.1.0-beta-win-x64.zip` and `SHA256SUMS.txt` from the [beta release](https://github.com/kubastrony15-star/MonitorCrop/releases/tag/v0.1.0-beta).
2. In PowerShell, run `Get-FileHash .\MonitorCrop-v0.1.0-beta-win-x64.zip -Algorithm SHA256` and compare the result with the ZIP entry in the checksum file.
3. Extract the archive and run **MonitorCrop.exe** as a regular user. The app is portable and unsigned. The ZIP includes the matching source, documentation and license.

## Fit the desktop

1. Select the damaged display. Check its signal size and refresh rate. Use **Refresh** if you reconnected a monitor. Changing the primary display requires an extra confirmation.
2. Enter **Left**, **Top**, **Right** and **Bottom** in physical pixels. For the example above, set **Left** to 322 and leave the other fields at zero. Check the preview and click **Validate**.
3. Choose **Test**. Check the edges, pointer, taskbar and image proportions on the panel. This trial reverts automatically. **Esc** or **Revert now** ends it early.
4. To save a working layout, choose **Apply**, then **Keep changes**. The 15-second countdown starts just before Windows switches modes. Validation and readback prevent a rejected or mismatched layout from being confirmed.

**Shortcuts** let you save a size and alignment or explicit X/Y offsets. Choose **+ New shortcut**, enter your dimensions and save. Clicking a shortcut loads and validates the settings. You still choose when to apply them. There are three slots per signal size, shared by displays of that size under your Windows account.

Use **PL** or **EN** to switch languages. **Diagnostics** shows the Windows API calls and error codes.

## Missing resolution or error 31

If Windows rejects the layout, check whether it lists the exact desktop size. Error 31 alone does not identify the cause. A listed size can still fail validation at the current refresh rate.

If the size is missing, [Scaled Resolution Editor (SRE) by ToastyX](https://www.monitortests.com/forum/Thread-Scaled-Resolution-Editor-SRE) may help. SRE is an optional third-party tool that edits driver settings and may require administrator access.

1. Note the requested desktop size. Finish any trial and close MonitorCrop.
2. In SRE, select the GPU driving this display and export a backup.
3. Add the exact desktop width and height. Preserve existing entries, signal timing and refresh rate.
4. Save, restart Windows and validate again. Test the result before keeping it.

To undo the SRE change, import your backup or use **Default** in SRE and restart. A driver update can reset the list. MonitorCrop does not install SRE or edit that list.

## Recover the picture

- **During a trial**, leave the display connected and let the 15 seconds expire. A separate process attempts to restore the previous layout if you close the app, the geometry changes or you do not confirm. Recovery depends on Windows, the driver and the worker remaining responsive.
- **After an interrupted trial**, reconnect the displays and reopen the app in the same Windows account and session, or run `.\MonitorCrop.exe --recover`.
- **After a confirmed change**, use **Reset** on the account that saved the original layout. Verify the picture and choose **Keep changes**. A confirmed reset clears that display's backup.
- **If the desktop is inaccessible**, use another display or [Windows Startup Settings](https://support.microsoft.com/en-us/windows/experience/startup-boot/windows-startup-settings) to reach low-resolution video or Safe Mode. Undo SRE changes separately.

Before removing the app, reset saved changes and disable optional startup. Keep your backups until the picture is usable again.

## Tested hardware and limits

Tests used Windows 11 x64 with a Radeon RX 7600 XT and two extended displays. The initial tests used Windows build 26300 and driver 32.0.32029.2010.

| Display | Observed result |
| --- | --- |
| AOC C27G2ZE (27G2G8), HDMI | 1598 × 1080 at X = 322, Y = 0, mapped 1:1 inside 1920 × 1080 at 240 Hz after adding the size with SRE. |
| AOC G2490W1G4, DisplayPort | The primary display stayed at 1920 × 1080, 144 Hz. Cropping this panel was not tested. |

The saved layout survived a Windows restart, a monitor power cycle and sign-in to another local account without reopening MonitorCrop. The 15-second rollback and Reset also worked.

**Use borderless fullscreen in games.** In a D3D11 test, borderless mode kept the crop. Exclusive DXGI fullscreen stretched the image and reset X to zero. On exit, Windows restored the saved layout in one test. An earlier temporary crop did not return. MonitorCrop does not automatically reapply a profile after a game. Check the preview and reapply your shortcut if needed.

Other GPUs, displays, games and single-monitor operation remain unverified on hardware. Cloned or rotated targets and layouts that require moving another display are unsupported. The usable desktop must be rectangular.

## Build from source

In 64-bit PowerShell, run these commands from the extracted source directory.

```powershell
.\build.ps1
.\test.ps1
.\bin\x64\MonitorCrop.exe
```

The build uses the .NET Framework x64 C# compiler, WinForms and System.Drawing. It downloads no packages. The default tests simulate displays. See the [FAQ](FAQ.md#how-do-i-run-the-tests-or-build-a-release) for UI checks, repeated tests, packaging and optional startup.

## Privacy and license

MonitorCrop has no telemetry or automatic updater. Shortcuts, trial logs and backups are stored per user under `%LOCALAPPDATA%\MonitorCrop`. Keep that directory private. Backups contain device paths. Review diagnostic text and screenshots before sharing them.

© 2026 MonitorCrop contributors. [GNU GPL-3.0-only](LICENSE), without warranty. See [code origin and license review](PROVENANCE.md).
