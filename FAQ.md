# MonitorCrop FAQ

[User guide](README.md) · [Polski](FAQ.pl.md)

### Can I avoid a damaged corner without losing a whole strip?

Windows needs a rectangular desktop. For a damaged corner, try cropping from one edge first and compare how much space you keep. For example, on a 1920 × 1080 panel, a damaged 100 × 80 area in the top left can be avoided with either a 100 px left margin or an 80 px top margin. Check which resulting resolution the driver accepts.

### How do I create a button for my own resolution?

Select the display and click **+ New shortcut**. Enter the width and height in pixels, then choose the alignment. For damage on the left, **Top right** keeps the right edge flush. For a custom position, enter X from the left and Y from the top. Save the shortcut and check the preview. Use **•••** to edit or delete it.

### Why is my desktop smaller than the working area?

At 1:1, each desktop pixel occupies one signal pixel. A 1280 × 720 desktop on a 1920 × 1080 signal leaves 360 unused rows. To use the full height with 322 damaged columns on the left, request 1598 × 1080 at X = 322 and Y = 0. Use the actual signal dimensions shown for your display.

### Why are Test and Apply unavailable?

Choose **Validate** after changing margins. Both buttons stay disabled if the current layout already matches, the input is invalid, or Windows rejects the request. Check the message below the shortcuts and open **Diagnostics** for the exact API result.

### Does error 31 mean I need SRE?

Error 31 is generic. Check whether Windows lists the exact source size. If it is missing, see the [SRE instructions](README.md#missing-resolution-or-error-31). A listed mode can still fail at the current refresh rate or display layout. Do not force a rejected mode.

### What if the picture disappears?

Leave the display connected and wait 15 seconds without confirming. Press **Esc** if MonitorCrop has focus. If a trial was interrupted, reopen the app in the same Windows session. If you already kept a change, use **Reset** and confirm the restored picture. See [recovery instructions](README.md#recover-the-picture).

### Will the crop survive a game or a restart?

Use **borderless fullscreen**. Exclusive DXGI fullscreen removed the offset and enabled stretching in the D3D11 test. Check the current geometry after leaving a game. A confirmed change requests a Windows save. On the tested Radeon setup, the saved crop survived a Windows restart, monitor power disconnection and sign-in to another local Windows account without opening MonitorCrop. Shortcuts and recovery files remain per-user. Persistence on other configurations has not been verified. A saved shortcut lets you validate and reapply the settings.

### Which hardware has been tested?

The confirmed crop used an AOC C27G2ZE over HDMI with a Radeon RX 7600 XT. The other display remained unchanged. See [tested hardware and limits](README.md#tested-hardware-and-limits) before drawing conclusions about another setup.

### When will NVIDIA support be available?

NVIDIA compatibility testing is planned for a future release. There is no confirmed release date yet. If you have an NVIDIA GPU and a damaged monitor, a compatibility report would be useful.

### What about Intel graphics?

Intel graphics have not been tested yet. Compatibility is still to be investigated; there is no release schedule for Intel support.

### Will MonitorCrop reduce my refresh rate?

On the tested Radeon RX 7600 XT setup, the monitor retained its 240 Hz signal and 1:1 pixel mapping. Other drivers may reject the requested configuration. See the [tested hardware and limits](README.md#tested-hardware-and-limits).

### What should I include in a bug report?

Include the app version, Windows build, GPU and driver version, monitor model, connection, signal size, refresh rate, margins and API error code. Review any copied output. Remove serial numbers, device paths, usernames and unrelated windows from screenshots. Keep recovery journals and saved configurations private.
