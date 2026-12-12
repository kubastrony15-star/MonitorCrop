# MonitorCrop v0.1.0-beta · Code and license review

Reviewed 13 December 2026. [English guide](README.md) · [Instrukcja po polsku](README.pl.md)

**Finding.** The inspected release contains a separate implementation of the Windows display calls. No copied ScreenShift application logic, user-facing prose, assets or binaries were identified in the release files. The reference was consulted during prototype development. This was not a clean-room process. There is no earlier commit history available for this review. A file comparison cannot establish authorship, rule out every form of derivation or resolve contractual questions. This is a technical review, not legal clearance.

## Distribution terms

- The project owner selected [GNU GPL version 3 only](LICENSE), identified as [GPL-3.0-only](https://spdx.org/licenses/GPL-3.0-only.html), for MonitorCrop. The project notice is Copyright © 2026 MonitorCrop contributors. The full license is the [GNU text](https://www.gnu.org/licenses/gpl-3.0.txt), SHA-256 `3972dc9744f6499f0f9b2dbf76696f2ae7ad8af9b23dde66d6af86c9dfb36986`. The license text is embedded in the EXE and available in Diagnostics.
- The portable archive includes the matching source archive, build and installation scripts, tests, icon generator and license. Keep these together when distributing binaries. Review [GPLv3 sections 4–6](https://spdx.org/licenses/GPL-3.0-only.html) before redistributing a changed build.
- [ScreenShift by Bluremind](https://github.com/Bluremind/ScreenShift) is a reference. Its [Personal Use License 1.0](https://github.com/Bluremind/ScreenShift/blob/004f3632d8c8f972986edfd06f53d436e89184a4/LICENSE) limits use beyond private purposes, including use to build a product (section 2f), prohibits distributing modified versions (section 3) and restricts redistribution of its parts (section 4). MonitorCrop’s GPL grant does not cover that material. The release neither bundles it nor needs it to build or run. Prior exposure and the scope of section 2f warrant review by the project owner before publication. If any reference material was incorporated outside the reviewed files, resolve rights or remove it before release.

## What was checked

The comparison used [revision 004f3632d8c8f972986edfd06f53d436e89184a4](https://github.com/Bluremind/ScreenShift/tree/004f3632d8c8f972986edfd06f53d436e89184a4). SHA-256 of the reference `ScreenShift.cs` was `a168695eb01c37a75df69e590c6af04154633b7b9daf2cdcdfb688d770438b50`. SHA-256 of its license was `65dace872b823709a38d3f21d330bca121628be239abe3ab191795a37caf1a96`. Files were read for comparison in memory. No MonitorCrop sources were uploaded to a comparison service.

| Area | Evidence |
|---|---|
| Source comparison | Compared the C# in `src`, `tests` and `tools` against the reference application and assembly metadata. Compared the four PowerShell scripts to the reference build and test scripts. Checked both guides against the two reference READMEs. |
| Method | Reviewed matching whitespace-normalized lines of 25 or more characters, matching double-quoted strings of 16 or more characters and the longest exact contiguous token runs per file pair. Tokens were word sequences and single punctuation characters. This method can miss rewritten or rearranged code. |
| Overlap | Common lines were framework imports, WinForms overrides and initialization, structure attributes and PowerShell error handling. The two longer matching C# string values were Windows API names. The longest exact C# run was 18 tokens in namespace imports. PowerShell shared a 33-token run around the standard .NET Framework compiler location. |
| Design | MonitorCrop builds a per-path plan with independent source, target and image indices. It checks other paths and desktop adjacency, validates the requested exact rectangle, runs a separate recovery process, verifies CCD and GDI, and stores shortcuts by signal size. The UI, tests and files were reviewed independently of the textual overlap count. |
| Dependencies | The C# sources build against Windows and .NET Framework libraries. The EXE calls the system user32 library. No NuGet packages, copied SDK files, AMD ADL redistributables, device firmware, third-party executables or bundled fonts are required. The optional [SRE utility](https://www.monitortests.com/forum/Thread-Scaled-Resolution-Editor-SRE) is linked separately. |
| Graphics and privacy | `tools/MakeIcon.cs` draws the logo using geometry. The two guide images show MonitorCrop with a user-created example on the tested hardware. The package is assembled from an explicit list in `release.ps1`. Local logs, device paths, recovery data, build caches and the private hardware diagnostics are excluded. |

## API references

The display data model uses [QueryDisplayConfig](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig), [DISPLAYCONFIG_DESKTOP_IMAGE_INFO](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-displayconfig_desktop_image_info) and [SetDisplayConfig](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setdisplayconfig). Availability hints use [EnumDisplaySettingsExW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumdisplaysettingsexw). The fullscreen observation was made with a separate Direct3D probe using [GetFullscreenState](https://learn.microsoft.com/en-us/windows/win32/api/dxgi/nf-dxgi-idxgiswapchain-getfullscreenstate).

## Podsumowanie po polsku

W sprawdzanych plikach nie znaleziono przejętej logiki aplikacji, treści instrukcji, grafik ani binariów ScreenShift. Zbieżności dotyczyły typowych deklaracji systemowych i kodu obsługi Windows. Wcześniejsza analiza ScreenShift oznacza, że nie był to proces izolowany od kodu referencyjnego. Brakuje też wcześniejszej historii commitów. Przed publikacją należy ocenić znaczenie punktu 2f licencji ScreenShift dla wcześniejszych prac. Porównanie plików nie rozstrzyga tej kwestii prawnej. Licencja GPL-3.0-only dotyczy własnych materiałów MonitorCrop.
