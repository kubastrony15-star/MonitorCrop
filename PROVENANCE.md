# Code origin and license

[English guide](README.md) · [Polski](README.pl.md)

MonitorCrop uses Windows Display Configuration (CCD) APIs. It does not bundle ScreenShift or SRE, nor does it need either program at build time.

## License and reference

MonitorCrop's own materials are distributed under [GNU GPL-3.0-only](LICENSE). The portable package includes the license, corresponding source and build scripts. Keep the appropriate source and license information with redistributed builds, as required by the GPL.

[ScreenShift by Bluremind](https://github.com/Bluremind/ScreenShift) was consulted during prototype development. This was not a clean-room implementation. A technical comparison on 13 December 2026 identified no copied ScreenShift application logic, user-facing text, graphics or binaries in the reviewed release. Shared text was mainly framework declarations and standard Windows build code.

ScreenShift has a separate [Personal Use License 1.0](https://github.com/Bluremind/ScreenShift/blob/004f3632d8c8f972986edfd06f53d436e89184a4/LICENSE). In particular, section 2f restricts use to build a product, section 3 restricts distribution of modified versions and section 4 restricts redistribution of its parts. MonitorCrop's GPL license does not grant rights to ScreenShift material.

**Publication note:** The earlier exposure to ScreenShift and the scope of section 2f still need to be resolved before public distribution. A source comparison is not legal clearance or proof of independent authorship. Earlier prototype commit history was not available for the review. Any incorporated reference material outside the reviewed files must be removed or cleared for distribution.

<details>
<summary>Technical comparison notes (13 December 2026)</summary>

Reference revision: [004f3632d8c8f972986edfd06f53d436e89184a4](https://github.com/Bluremind/ScreenShift/tree/004f3632d8c8f972986edfd06f53d436e89184a4).

- Reference `ScreenShift.cs` SHA-256: `a168695eb01c37a75df69e590c6af04154633b7b9daf2cdcdfb688d770438b50`.
- Reference license SHA-256: `65dace872b823709a38d3f21d330bca121628be239abe3ab191795a37caf1a96`.
- Compared C# files in `src`, `tests` and `tools`, the four PowerShell scripts, and both READMEs with the reference application, metadata, scripts and guides.
- Compared whitespace-normalized lines of at least 25 characters, quoted strings of at least 16 characters, and exact contiguous token runs (words and individual punctuation). The longest C# match was 18 tokens in imports. PowerShell shared a 33-token run around the standard .NET Framework compiler path. Longer shared C# strings were Windows API names. This method can miss rewritten or rearranged code.
- MonitorCrop's layout plan, per-path indices, adjacency checks, separate recovery process, CCD/GDI verification, shortcuts, UI and tests were also reviewed independently of the textual overlap count.
- The program uses Windows and .NET Framework libraries. No NuGet packages, copied SDK files, AMD ADL redistributables, device firmware, third-party executables or fonts are bundled. SRE is linked separately. The logo is drawn by `tools/MakeIcon.cs`.
- `release.ps1` packages an explicit list of files. Local logs, device paths, recovery data, build caches and private hardware diagnostics are excluded. The comparison read reference files in memory; no MonitorCrop source was uploaded to a comparison service.
- The GPLv3 text is embedded in the EXE and available in Diagnostics. License SHA-256: `3972dc9744f6499f0f9b2dbf76696f2ae7ad8af9b23dde66d6af86c9dfb36986`.

</details>

## Follow-up comparison · 23 December 2026

The project owner specified the damaged area, hardware and test goals and reported observations from the physical monitor. ChatGPT and Codex generated the implementation. The available Codex history records access to the reference C# source before the first prototype files were created. The first recorded edits already use typed display paths and per-monitor mode indices. The development history is incomplete, and this review cannot establish the origin of every generated line.

The review covered all nine commits through `e1f3d92`, the local candidate and the available C# prototype snapshot. Between the reference revision above and [612fe4c](https://github.com/Bluremind/ScreenShift/tree/612fe4cea3c6ee4ea89f942c7be8fdc5845e18f1), the compared source and license files were unchanged. Both versions of the guides were checked.

| Area | MonitorCrop implementation | Relevant distinction |
| --- | --- | --- |
| Display layout | [DisplayNative.cs](src/DisplayNative.cs), [DisplayConfiguration.cs](src/DisplayConfiguration.cs) | Typed Windows structures, per-path indices, adapter and mode checks, retries on buffer changes. The reference reads one path through byte offsets. |
| Desktop geometry | [CropPlan.cs](src/CropPlan.cs) | Exact margins, a 1:1 rectangle and a connected desktop layout. The reference offers centered modes and proportional scaling. The closest conceptual overlap is the use of the Windows desktop image fields. |
| Recovery | [TrialEngine.cs](src/TrialEngine.cs), [TrialStorage.cs](src/TrialStorage.cs) | A separate worker verifies live state and uses a per-session journal. The reference handles confirmation in its application process. |
| Interface | [MonitorForm.cs](src/MonitorForm.cs), [CropPreview.cs](src/CropPreview.cs), [MakeIcon.cs](tools/MakeIcon.cs) | Monitor selection, an in-window preview, saved shortcuts and an icon drawn from geometry. No reference artwork is bundled. |

The review found no identifiable reference implementation, creative text or assets to remove. A common API or result alone does not establish copying. Whether past use of reference materials was subject to section 2f is a separate question. The [author's commercial guidance](https://github.com/Bluremind/ScreenShift/blob/004f3632d8c8f972986edfd06f53d436e89184a4/COMMERCIAL.md) discusses products built on the source code. The comparison cannot reconstruct the full development process or decide whether a contract was formed.

## Windows API references

- [QueryDisplayConfig](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig)
- [DISPLAYCONFIG_DESKTOP_IMAGE_INFO](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-displayconfig_desktop_image_info)
- [SetDisplayConfig](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setdisplayconfig)
- [EnumDisplaySettingsExW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumdisplaysettingsexw)
- [GetFullscreenState](https://learn.microsoft.com/en-us/windows/win32/api/dxgi/nf-dxgi-idxgiswapchain-getfullscreenstate) (used in a separate prototype test)

## Po polsku

MonitorCrop wykorzystuje API Windows. Implementację wygenerowano przy użyciu ChatGPT i Codex na podstawie wymagań oraz obserwacji użytkownika. Dostępna historia Codex potwierdza wgląd w kod ScreenShift przed utworzeniem pierwszych plików prototypu. W przeglądzie z 13 grudnia 2026 r. nie znaleziono skopiowanej logiki, tekstów, grafik ani binariów ScreenShift. Nie jest to jednak dowód niezależnego autorstwa ani zgoda prawna na publikację. Brakuje wcześniejszej historii commitów. Przed publicznym wydaniem należy rozstrzygnąć znaczenie punktu 2f licencji ScreenShift dla wcześniejszych prac. GPL-3.0-only dotyczy własnych materiałów MonitorCrop.
