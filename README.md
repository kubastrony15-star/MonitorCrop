# <img src="docs/logo.png" width="40" height="40" alt=""> MonitorCrop

**v0.1.0-beta** · Windows 11 x64 · English / [Polski](README.pl.md) · [FAQ](FAQ.md) · [GPL-3.0-only](LICENSE)

Move the Windows desktop away from a damaged edge of a monitor. Set four margins in pixels or save a resolution and its position as a shortcut. MonitorCrop requests a smaller desktop at **1:1** inside the existing signal. The taskbar and pointer use the desktop bounds reported by Windows. The hatched area appears only in the preview.

![MonitorCrop showing an example user shortcut, the four margins and the requested desktop area](docs/monitorcrop-en.png)

The screenshot shows a user-created shortcut on a previously configured display. A new installation starts with empty shortcut slots. The editor reads the current display settings.

## Before you start

- Save your work. A mode change can blank the screen briefly or move windows. Keep another way to reach Windows available, especially on a single screen.
- Use a local Windows 11 x64 desktop with .NET Framework 4.8 or later. A single display or an independent source in **Extend** mode is required. The driver must expose a virtual desktop image, support the requested source size and accept the display configuration.
- **Use borderless fullscreen in games.** Exclusive DXGI fullscreen removed the offset and enabled stretching in our test. See [tested hardware](#tested-hardware-and-limits).

## Install or build

This repository contains source code. If you have the portable package, verify its SHA-256 checksum, extract `MonitorCrop-v0.1.0-beta-win-x64.zip` and run `MonitorCrop.exe` as a regular user. The EXE runs on its own. The package also contains the license, guides and corresponding source. This beta is unsigned.

To build from a checkout or extracted source archive, open 64-bit PowerShell in the project root and run the following commands. The scripts use the .NET Framework x64 C# compiler, WinForms and System.Drawing. They do not download packages.

```powershell
.\build.ps1
.\test.ps1
.\bin\x64\MonitorCrop.exe
```

The default test suite uses simulated displays in an isolated directory. Run `.\test.ps1 -Repeat 30` for 30 consecutive runs. Each run uses the real 15-second countdown and checks recovery with locked files, a closed window and a terminated owner process. Allow about ten minutes. The suite stops on the first failure.

Run `.\test.ps1 -UI` separately to test the editor, language switch and handling of a temporarily or persistently locked result. It reads the local displays and validates a candidate without applying it. Screenshots stay in `bin\checks`. The `.\release.ps1` script builds, runs the default suite and creates local archives under `dist`. It never publishes.

Optional all-users startup is available from the source directory after building. Check `.\autostart.ps1 -Action Status`. In an elevated 64-bit PowerShell, `-Action Enable` copies the EXE into Program Files and registers the GUI at sign-in. `-Action Disable` removes the startup entry. It leaves the installed file in place. Startup does not automatically apply a shortcut.

## Fit the desktop

1. Select the damaged display. Check its number, name, signal size and current refresh rate. Use **Refresh** after reconnecting a monitor. Changing the primary display requires a separate prompt.
2. Enter **Left**, **Top**, **Right** and **Bottom** in physical pixels. **Clear** sets all fields to zero in the preview. The desktop width is the signal width minus the left and right margins. Height uses the top and bottom margins.
3. Alternatively, click **+ New shortcut**. Enter a name, width and height. Choose an alignment or type the left and top offsets. For a 1920 × 1080 signal with 322 damaged columns on the left, enter 1598 × 1080 and choose **Top right**. Check X = 322 and Y = 0. **Save shortcut** stores the button locally and validates it. The **•••** menu edits or deletes it.
4. You have three shortcut slots for each signal size. They are shared by displays with that size under your Windows account. Clicking one loads the exact dimensions and validates the selected display. It never switches displays or changes the image automatically.
5. For manual margins choose **Validate**. Windows checks the original and proposed layouts with `SDC_VALIDATE`. Changes to the inputs invalidate the result. A rejected size is never silently replaced. If the current configuration already matches, Test and Apply stay disabled.
6. Click **Test**. Check every edge, pointer travel, taskbar and the shape of a circle on the physical panel. The separate recovery process restores the previous layout after 15 seconds. **Esc** or **Revert now** returns sooner. A test cannot save.
7. For a persistent change, click **Apply** and then **Keep changes** while the countdown is running. The 15-second budget starts before Windows applies the mode. Verification takes part of that time. A timeout, lost geometry or GUI exit triggers rollback. Only a confirmed change requests a Windows database save.

Switch the interface with **PL** or **EN**. The language choice is stored per Windows user.

## Missing resolution or error 31

The app checks the list of desktop sizes returned by `EnumDisplaySettingsExW`. A listed size can still fail validation at the current signal timing. An unavailable list is shown separately. Error 31 is generic. Check **Diagnostics** for the API, flags and return code.

If the exact source size is missing, consider [Scaled Resolution Editor (SRE) by ToastyX](https://www.monitortests.com/forum/Thread-Scaled-Resolution-Editor-SRE). This separate utility edits driver settings and may request administrator access. Its author lists AMD/ATI and NVIDIA, excluding Intel. This describes SRE alone.

1. Note the requested **desktop** size in MonitorCrop. Save your work and close MonitorCrop after any trial has finished.
2. Obtain SRE from its author. Select the GPU driving the affected screen and use **Export** to back up its existing list.
3. Add the exact width and height to the scaled resolution list. Preserve existing entries. Leave the physical timing and refresh rate alone.
4. Save with **OK**, restart Windows, reopen MonitorCrop, select the display and validate again. Test before keeping anything. A driver update can reset the list.
5. To undo an SRE change, import the backup or use **Default** in SRE and restart. Use Windows Safe Mode if necessary. MonitorCrop never installs SRE, edits these entries or flashes firmware.

## Recover the picture

- **During a trial**, do not confirm a bad image. Wait for automatic rollback or press Esc with the app focused. Keep the display connected. The worker runs from the same EXE in a separate process.
- **If a trial file is busy**, confirmation stays disabled while the countdown is unreadable. The worker keeps its own deadline. A busy result file after the trial may delay the status message. Check the current picture before trying again.
- **After an interruption**, reconnect the same displays and reopen MonitorCrop under the same Windows account and session. The app attempts recovery from an unfinished journal. You can also run `.\MonitorCrop.exe --recover`. This command handles interrupted trials, not a confirmed configuration. If both processes are killed or Windows stops responding, the 15-second deadline cannot be guaranteed.
- **After keeping changes**, select the display, click **Reset**, verify the restored image and click **Keep changes**. Reset needs the original snapshot saved before the first confirmed crop for that device. A confirmed reset clears that snapshot. Windows may identify a reconnected panel differently.
- If the picture stays unusable, use another display or [Windows Startup Settings](https://support.microsoft.com/en-us/windows/experience/startup-boot/windows-startup-settings) to reach low-resolution video or Safe Mode. Restore a known working Windows resolution and undo any SRE change separately.
- To uninstall, first reset any saved crop and disable optional startup. Close the program and remove its files. Keep the local data until the display is restored.

## Tested hardware and limits

The following observations come from protected prototype trials and subsequent manual checks of the beta on **one setup**. The beta also has separate validation and simulated recovery tests. A successful API result cannot confirm what an untested panel displays.

| Configuration | Observation |
|---|---|
| Windows 11 x64 build 26300, Radeon RX 7600 XT, driver 32.0.32029.2010 | Two active displays in Extend mode |
| AOC C27G2ZE (27G2G8), HDMI, 1920 × 1080 at 240 Hz | After adding the source size via SRE, 1598 × 1080 at X = 322, Y = 0 with identity scaling. All 117 desktop readbacks matched. The user saw all four edges and an undistorted circle in borderless D3D11. |
| AOC G2490W1G4, DisplayPort, 1920 × 1080 at 144 Hz | Unchanged primary display. Cropping this panel was not tested. |
| 1598, 1596 and 1592 × 1080 at 60, 120, 144 and 240 Hz | Windows accepted right-aligned validation. Of these combinations only 1598 × 1080 at 240 Hz was applied to the panel. |
| Exclusive DXGI fullscreen, custom D3D11 test | Switched to stretched scaling and X = 0. The temporary crop did not return on exit. Use borderless fullscreen and revalidate the shortcut after leaving a game if necessary. |

On 13 December 2026, manual checks on the same two-monitor setup confirmed that the 1598 × 1080 crop at 240 Hz persisted after disconnecting and reconnecting monitor power, restarting Windows and signing in to another local Windows account, without reopening MonitorCrop. The 15-second Test rollback and Reset to the native resolution also worked. The primary display remained unaffected during crop testing. These are observations on this setup, not guarantees for other drivers or configurations. Shortcuts and recovery data remain per-user.

Other GPUs, displays, connections, games and single-display operation have no hardware confirmation here. Cloning the selected source and rotating the selected panel are unsupported. Some arrangements cannot maintain a continuous desktop without moving another display. MonitorCrop refuses those requests. The driver may reject a listed resolution or alter the geometry. The app checks CCD and GDI during trials and does not fight games for control.

## Privacy and license

MonitorCrop has no telemetry or updater. Only the explicit SRE link opens a browser. Settings, trial journals and backups are local to `%LOCALAPPDATA%\MonitorCrop`. Snapshots need Windows device paths for safe restoration. Never post that directory. Review diagnostic text and screenshots before sharing them.

Copyright © 2026 MonitorCrop contributors. Distributed under [GNU GPL version 3 only](LICENSE), without warranty. [Code origin and license review](PROVENANCE.md).
