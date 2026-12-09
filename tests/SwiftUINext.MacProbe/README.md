# macOS runtime probes

Build the native framework, then build `MacProbe.csproj`. Compile `Plain.swift`
with `xcrun swiftc -parse-as-library` and `EnableAX.swift` with `xcrun swiftc`.
The helper takes only the PID of a probe that you started. It enables SwiftUI's
AX tree through an external client; it does not read other apps or system menus.

Set `PROBE_OUTPUT` to an evidence directory and `GAP_MODE` to:

- `window`: `WindowGroup.DefaultSize(1120, 680)`, `.Help(...)`, and
  `.ScaleEffect(...)` with a default anchor and an explicit top-leading anchor.
- `scroll` or `list`: overflowing custom-label buttons in a split-view sidebar.

Each app writes its own AX attributes and captures after ten seconds, then
terminates. Call `EnableAX <PID>` before the capture to include AX attributes.
`PROBE_RESIZE=960,540` resizes the owned window after four seconds. It does not
change the scene's default size.

For the window pair, use fresh bundle IDs and preserve framework symlinks when
copying a .NET app (`ditto` or `shutil.copytree(..., symlinks=True)`). Sign the
copies after changing their IDs. Do not delete saved window state. Run both
apps once without resizing, once with `PROBE_RESIZE=960,540`, then once without
resizing again. Store captures and `app.log` in `initial-next`, `initial-plain`,
`resized-next`, `resized-plain`, `restored-next`, and `restored-plain`. Then run:

```bash
python3 tests/SwiftUINext.MacProbe/measure.py "$OUT"
```

The check requires initial content bounds of 1120 x 680, resized/restored bounds
of 960 x 540, the exact help hint, and exact paired content pixels. It includes
an unchanged arrow, a horizontally mirrored arrow, and a scaled arrow with an
explicit anchor. Different application titles are excluded.

## Capture limitation

The apps capture both `window.contentView` and its superview. Ailoha's macOS
capture path uses `contentView.cacheDisplay`. At 900 x 700 and 1280 x 420,
both plain SwiftUI and Next can omit overflowing custom-label sidebar rows
from this capture even though AX exposes the rows. A title/system-image button
can draw where a custom HStack label does not. This does not establish a
Next-only runtime defect. The parent capture draws the detail content but can
still omit the custom-label sidebar.

To compare through Ailoha, inject the test shim and set `AILOHA_AGENT_PORT` to
an approved free port. This extends the probe lifetime to 60 seconds. Check
the listener PID and executable before every request. Never send requests to
a port after the owned probe exits or if another app owns it.
