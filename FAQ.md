# MonitorCrop FAQ

[User guide](README.md) · [Polski](FAQ.pl.md)

### Can I crop just a damaged corner?

The Windows desktop is rectangular. Compare cropping from the top or side and choose the option that leaves the most usable space and passes validation.

### Can I use a custom resolution?

Yes. Use **+ New shortcut** to enter the desktop size and alignment, or set the four margins directly. For a 1920 × 1080 signal with 322 damaged columns on the left, use 1598 × 1080 at X = 322, Y = 0. See the [setup guide](README.md#fit-the-desktop).

A 1280 × 720 desktop will leave 360 unused rows inside a 1080-line signal at 1:1. To keep the full height, request a desktop that is 1080 pixels tall.

### Do I need SRE?

Only if the driver does not expose a suitable desktop size. Once added, SRE does not need to be running. Error 31 alone does not establish that a size is missing. Even a listed size can fail validation. See the [SRE guide](README.md#missing-resolution-or-error-31).

### Why are Test and Apply disabled?

Click **Validate** after changing the margins. These buttons are unavailable when the settings already match, the dimensions are invalid or Windows rejects the layout. Check the status message and Diagnostics.

### What if the screen goes black?

Do not confirm. Leave the monitor connected and wait for rollback, or press Esc if the app has focus. For interrupted or previously saved changes, follow the [recovery instructions](README.md#recover-the-picture).

### Will the crop survive a restart or a game?

On the tested Radeon setup, it survived a Windows restart, monitor power disconnection and signing in to another local account. MonitorCrop did not need to be running. Shortcuts and recovery data are still per-user; use the account that saved the original layout for Reset.

Borderless fullscreen preserved the crop in D3D11. Exclusive DXGI fullscreen stretched the picture. The saved crop returned on exit in one test, while an earlier temporary crop did not. MonitorCrop does not monitor game exits. Check the image and reapply the shortcut if needed.

### Does it work on NVIDIA or Intel? Will it lower my refresh rate?

The tested Radeon RX 7600 XT with AOC C27G2ZE kept its 240 Hz signal and 1:1 mapping. Other hardware is unverified. NVIDIA testing is planned, with no release date. Intel has not been tested either. Compatibility depends on the driver; see [tested hardware](README.md#tested-hardware-and-limits).

### How do I run the tests or build a release?

After [building](README.md#build-from-source), run `.\test.ps1` for the simulated display tests. `.\test.ps1 -Repeat 30` runs them 30 times, including the actual 15-second timer, file locks, UI closure and owner process termination. The series takes about ten minutes and stops on failure. `.\test.ps1 -UI` checks the UI and validates the local display configuration without applying it. Screenshots are saved in `bin\checks`.

`.\release.ps1` builds and tests from the packaged source, then creates the portable EXE, ZIPs and checksums under `dist`. It does not publish them.

GitHub Actions runs the same script for pull requests, pushes to `main`, manual runs, and version tags. Branch builds and manual runs let you check the package without publishing it. Download the artifact within seven days.

To publish, update the version in `src/AssemblyInfo.cs` and `release.ps1`, then push a new tag matching the executable's product version with a leading `v` (for example, `v0.2.0-beta`). After tests pass, GitHub Actions automatically publishes the portable ZIP, source ZIP, and `SHA256SUMS.txt` in the repository receiving the tag. A hyphen in the version marks a prerelease. Review distribution permissions before pushing the tag.

### Can I start it with Windows?

Optional all-users startup is available after building from source. Run `.\autostart.ps1 -Action Status` to check it. Use `-Action Enable` in an elevated 64-bit PowerShell to copy the EXE into Program Files and register the GUI at sign-in. `-Action Disable` removes the entry but leaves the installed file. Startup does not automatically apply a crop.

### What should I include in a bug report?

App version, Windows build, GPU and driver version, monitor and connection, signal size, refresh rate, margins and API error code. Remove serial numbers, device paths, usernames and unrelated windows from logs or screenshots. Do not upload recovery journals.
