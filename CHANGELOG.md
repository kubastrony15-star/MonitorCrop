# Changelog

## v0.1.0-beta

First beta for Windows 11 x64.

### Desktop fitting

- Set independent pixel margins on any edge of an unrotated display.
- Preview the usable area, validate the exact size and check the applied geometry through Windows CCD and GDI.
- Save three resolution and alignment shortcuts per signal size. Switch between English and Polish.

### Recovery

- Test a layout with a 15-second rollback. Save only after confirmation and reset from a per-display backup.
- Handle concurrent access to trial files without extending the rollback deadline.
- Preserve later changes to other displays when recovering an interrupted trial from its journal.

### Compatibility

- Verified 1598 × 1080 at X = 322 on a 1920 × 1080, 240 Hz HDMI signal with a Radeon RX 7600 XT and an AOC C27G2ZE. This setup required adding the desktop size in SRE.
- Borderless D3D11 preserved the crop. Exclusive fullscreen can stretch the image. Restoration on exit varied between a saved and a temporary layout. See [tested hardware and limits](README.md#tested-hardware-and-limits).
