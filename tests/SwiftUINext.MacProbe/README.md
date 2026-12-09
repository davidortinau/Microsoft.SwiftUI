# macOS runtime probes

Build the native framework, then build `MacProbe.csproj`. Compile `Plain.swift`
with `xcrun swiftc -parse-as-library` and `EnableAX.swift` with `xcrun swiftc`.
The helper takes only the PID of a probe that you started. It enables SwiftUI's
AX tree through an external client; it does not read other apps or system menus.

Set `PROBE_OUTPUT` to an evidence directory and `GAP_MODE` to:

- `window`: `WindowGroup.DefaultSize(1120, 680)`, `.Help(...)`, and
  `.ScaleEffect(...)` with a default anchor and an explicit top-leading anchor.
- `scroll` or `list`: overflowing custom-label buttons in a split-view sidebar.
- `toolbar-visible` or `toolbar-hidden`: native window-toolbar chrome.
- `window-zero` or `window-negative`: native default-size clamping at zero or -100.
- `labels-visible` or `labels-hidden`: a grouped Form with filled TextField and
  SecureField controls, with or without `.LabelsHidden()` on the Form.
- `modal-closed` or `modal-open`: background content hidden from AX only while
  a modal accessibility container is present.
- `modal-control`, `modal-no-traits`, or `modal-hidden-only`: a card with the
  modal trait alone, neither modifier active, or explicit AX hiding alone.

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

For the four toolbar/default-boundary modes, use a fresh bundle ID for each
mode and write results to `<mode>-next` and `<mode>-plain` directories. Run
`python3 tests/SwiftUINext.MacProbe/measure-toolbar.py "$OUT"`. The test compares
full paired images, checks that visibility changes the window chrome, and
compares the native content clamp for zero/negative default sizes.
The Next fixture also checks the runtime backstop for all three iOS-only bars
and rejects non-finite scale coordinates and anchors.

The compiler checks are:

```bash
# Must fail: tabBar is unavailable on macOS.
xcrun swiftc -parse-as-library -D TAB_BAR_ON_MACOS tests/SwiftUINext.MacProbe/Plain.swift -o "$OUT/unsupported"
# Must emit CA1416 for TabBar, NavigationBar, and BottomBar.
dotnet build tests/SwiftUINext.MacProbe/MacProbe.csproj -t:Rebuild -p:ToolbarPlatformWarnings=true
# Restore the regular fixture.
dotnet build tests/SwiftUINext.MacProbe/MacProbe.csproj -t:Rebuild
```

For the label pair, write captures and logs to `labels-visible-next`,
`labels-visible-plain`, `labels-hidden-next`, and `labels-hidden-plain`. Run
`python3 tests/SwiftUINext.MacProbe/measure-labels.py "$OUT"`. It checks exact
paired pixels, a visible difference between states, one AX node per field,
the filled text value, and the control labels retained in AX when hidden.

For the modal pair, write captures and logs to `modal-closed-next`,
`modal-closed-plain`, `modal-open-next`, and `modal-open-plain`. Include the three
control modes in matching `<mode>-next` and `<mode>-plain` directories. Run
`python3 tests/SwiftUINext.MacProbe/measure-accessibility.py "$OUT"`. It checks
exact paired pixels, hidden/visible background AX identifiers, modal controls,
and rejection of an unknown traits value. The controls check each modifier
alone. VoiceOver navigation is not tested by this AX-tree check.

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
