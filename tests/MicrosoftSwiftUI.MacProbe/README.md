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
- `sidebar-scroll`, `sidebar-short`, or `sidebar-tall`: source-shaped sidebar
  Scroll rows at 900 x 700, 1280 x 420, or 1280 x 900. These use 12 flexible-width
  plain custom button labels, 42-point row content, 4-point spacing, a divider,
  and 8-point container padding in a fixed 260-point balanced split sidebar.
- `l3-items`, `l3-empty`, with optional `-visible` or `-toggle` suffixes
  (KD-SH-L3): a balanced split view whose detail `NavigationStack` page has a
  40-point red top bar, with or without a `primaryAction` item. `-visible` adds
  `.toolbarVisibility(.visible, for: .windowToolbar)`; `-toggle` keeps the
  sidebar toggle instead of `toolbar(removing: .sidebarToggle)`.
- `hscroll`: twelve 60 x 40 tiles with 8-point spacing in a 300 x 80 horizontal
  scroll view: plain `ScrollView(.horizontal) { HStack(spacing: 8) }` and Microsoft.SwiftUI
  `HScroll` with `ShowsIndicators = true`.
- `uniform-scale`: 40-point squares scaled with one value, one value and an
  explicit anchor, named x only, and named y only.
- `font`: set `FONT_PATH` to `samples/MicrosoftSwiftUI.Settings/Resources/Fonts/Neucha.ttf`.
  Rows: `.custom("Neucha", fixedSize: 28)`, `Font(CTFont)` with
  `kCTFontCascadeListAttribute = [AppleSDGothicNeo-Regular]`, and `Font(CTFont)` with
  `kCTFontCascadeListAttribute = [AppleSDGothicNeo-Bold]`.

Each app writes its own AX attributes and captures after ten seconds, then
terminates. Call `EnableAX <PID>` before the capture to include AX attributes.
`PROBE_RESIZE=960,540` resizes the owned window after four seconds. It does not
change the scene's default size.

For the window pair, use fresh bundle IDs and preserve framework symlinks when
copying a .NET app (`ditto` or `shutil.copytree(..., symlinks=True)`). Sign the
copies after changing their IDs. Do not delete saved window state. Run both
apps once without resizing, once with `PROBE_RESIZE=960,540`, then once without
resizing again. Store captures and `app.log` in `initial-dotnet`, `initial-plain`,
`resized-dotnet`, `resized-plain`, `restored-dotnet`, and `restored-plain`. Then run:

```bash
python3 tests/MicrosoftSwiftUI.MacProbe/measure.py "$OUT"
```

The check requires initial content bounds of 1120 x 680, resized/restored bounds
of 960 x 540, the exact help hint, and exact paired content pixels. It includes
an unchanged arrow, a horizontally mirrored arrow, and a scaled arrow with an
explicit anchor. Different application titles are excluded.

For the four toolbar/default-boundary modes, use a fresh bundle ID for each
mode and write results to `<mode>-dotnet` and `<mode>-plain` directories. Run
`python3 tests/MicrosoftSwiftUI.MacProbe/measure-toolbar.py "$OUT"`. The test compares
full paired images, checks that visibility changes the window chrome, and
compares the native content clamp for zero/negative default sizes.
The Microsoft.SwiftUI fixture also checks the runtime backstop for all three iOS-only bars
and rejects non-finite scale coordinates and anchors.

The compiler checks are:

```bash
# Must fail: tabBar is unavailable on macOS.
xcrun swiftc -parse-as-library -D TAB_BAR_ON_MACOS tests/MicrosoftSwiftUI.MacProbe/Plain.swift -o "$OUT/unsupported"
# Must emit CA1416 for TabBar, NavigationBar, and BottomBar.
dotnet build tests/MicrosoftSwiftUI.MacProbe/MacProbe.csproj -t:Rebuild -p:ToolbarPlatformWarnings=true
# Restore the regular fixture.
dotnet build tests/MicrosoftSwiftUI.MacProbe/MacProbe.csproj -t:Rebuild
```

For the label pair, write captures and logs to `labels-visible-dotnet`,
`labels-visible-plain`, `labels-hidden-dotnet`, and `labels-hidden-plain`. Run
`python3 tests/MicrosoftSwiftUI.MacProbe/measure-labels.py "$OUT"`. It checks exact
paired pixels, a visible difference between states, one AX node per field,
the filled text value, and the control labels retained in AX when hidden.

For the modal pair, write captures and logs to `modal-closed-dotnet`,
`modal-closed-plain`, `modal-open-dotnet`, and `modal-open-plain`. Include the three
control modes in matching `<mode>-dotnet` and `<mode>-plain` directories. Run
`python3 tests/MicrosoftSwiftUI.MacProbe/measure-accessibility.py "$OUT"`. It checks
exact paired pixels, hidden/visible background AX identifiers, modal controls,
and rejection of an unknown traits value. The controls check each modifier
alone. VoiceOver navigation is not tested by this AX-tree check.

For the sidebar pair, use fresh bundle IDs and matching `<mode>-dotnet` and
`<mode>-plain` output directories. Run
`python3 tests/MicrosoftSwiftUI.MacProbe/measure-sidebar.py "$OUT"`. It checks all 12
row identifiers and both capture roots at the same sizes. Equal blank cache
captures are not proof that either app renders correctly on screen.
The native width preference must follow `toolbar(removing:)`, as it does in
the runtime; reversing them gives a 144-point native column instead of 260.

For on-screen drawing and scrolling (KD-SH-SCROLL), run
`tests/MicrosoftSwiftUI.MacProbe/run-scroll-onscreen.sh <plain|dotnet> <binary> sidebar-short "$OUT"`
for each app, then `python3 tests/MicrosoftSwiftUI.MacProbe/measure-scroll-onscreen.py "$OUT/sidebar-short"`.
`PROBE_SCROLL_BOTTOM=1` logs the window number at three seconds and scrolls every
`NSScrollView` to its bottom at six seconds with a programmatic scroll
(`NSClipView.scroll(to:)`). The runner sets `PROBE_RESIZE=1280,420`, waits (10 s
limit each) for exactly one `WINDOW` line and for the `RESIZED` line, takes the
top `screencapture -l` window-server image before `SCROLLED` is logged, and takes
the bottom image one second after it. It starts a new `runner.log` on each run.
The script requires drawn sidebar rows in both images, a changed bottom image,
and the same scroll geometry and equal sidebar pixels in plain and Microsoft.SwiftUI. For each
app on its own, it also checks the pixels, not only the log: the bottom image
must be the top image moved up by `y - from` points (`from` is the clip origin
before the scroll, minus the top content inset), and the last row (Row 11) must
be drawn in the last 46-point row pitch above the clip's bottom edge. Both
windows must be on displays with the same backing scale; the script stops with a
clear message if they are not. Measured: the Microsoft.SwiftUI `Scroll` sidebar draws on screen
and scrolls to the last row like plain SwiftUI, for a programmatic scroll only.
Known limit: user wheel and trackpad scrolling are not measured. Blank sidebars
in cache captures are a capture limitation, not a runtime gap. The terminal needs
Screen Recording permission.

`tests/MicrosoftSwiftUI.MacProbe/check-scroll-fixtures.sh` runs the measure on
`fixtures/scroll-onscreen/`. `pass` is a real 1x pair and must give EXIT 0. The
`red-*-derived` pairs are edited from that pair and must give EXIT 1: the last
rows (08-11) erased in both apps, a 100-point partial scroll built from rows of
the real top and bottom images while the logs still say 182, blank sidebars, and
a bottom image equal to the top image.

For the KD-SH-L3 pair, write captures to `<mode>/plain` and `<mode>/dotnet` for
all six `l3-*` modes. Set `PROBE_RESIZE=900,450` for both apps so the windows
have the same size. Run `python3 tests/MicrosoftSwiftUI.MacProbe/measure-l3.py "$OUT"`.
It rejects a pair whose logged bounds or capture sizes differ, and it converts the
red bar's row to points with the capture's backing scale.
Both apps log `topInset` (window frame height minus `contentLayoutRect` height),
and the script finds the red bar's top row in each capture. Plain SwiftUI has no
window toolbar when the sidebar toggle is removed and the page has no items: the
detail content starts at 32 points instead of 52. `.toolbarVisibility(.visible,
for: .windowToolbar)` does not change this; keeping the sidebar toggle does.
The script requires Microsoft.SwiftUI to equal plain in every mode, so a 20-point shift
between pages with and without toolbar items is native SwiftUI behavior.

For the scale pair, write captures to `dotnet` and `plain` directories. Run
`python3 tests/MicrosoftSwiftUI.MacProbe/measure-uniform-scale.py "$OUT"`. It checks
painted dimensions of 60 x 60 for uniform scaling, 60 x 40 for named x, and
40 x 60 for named y, plus exact paired pixels and the uniform finite-input
guard. Each app log must name its own folder (paths are resolved, so a relative
root or `/tmp` for `/private/tmp` is accepted) and give `bounds` and `topInset`.
The backing scale is the capture width divided by the logged width; it must be
1, 2 or 3. The script removes `topInset` times that scale rows (the title bar)
before any mask, so active traffic lights (#FF5F57 is saturated red) do not
enter the uniform mask, and it multiplies the expected sizes by the scale. The
title-bar and 2x fixtures used to test this were derived from real captures
(painted or resized), not captured from a key window or a 2x display. The
paired compare then crops each capture to its saturated square pixels, so
window titles do not enter the compare; the two apps' windows can differ in
size. The one-argument C# adapter resolves the ambiguity between two
native overloads whose remaining parameters are optional.
`samples/MicrosoftSwiftUI.Settings/ApiCompileFixtures.cs` calls `.ScaleEffect(1.5)` so
the normal Settings build fails with CS0121 if the adapter is removed.

## Startup guards

The Microsoft.SwiftUI probe checks C# API guards before it opens a window. A failed guard
aborts the probe with an unhandled exception. The guards that run depend on
`GAP_MODE`:

| Guard | Runs in | Output |
|---|---|---|
| Non-finite x/y scale and anchor throw | every mode | `GUARD rejected non-finite scale/anchor` |
| Invalid `Font.CTFont` name or size throws | every mode | `GUARD rejected invalid CTFont name/size` |
| `Animation.Spring()` writes `spring`, `Spring(x)` writes `spring:x:0.825:0` | every mode | `GUARD animation spec ...` |
| Non-finite uniform `ScaleEffect(s)` throws | `uniform-scale` | `GUARD rejected non-finite uniform scale` |
| Unknown accessibility traits throw | `modal*` | `GUARD rejected unknown accessibility traits` |
| NavigationBar, TabBar and BottomBar placements throw on macOS | `toolbar*` | `GUARD rejected <placement>` |

No script runs the MacProbe, so run these guards manually after a change to
those APIs. Build `MacProbe.csproj`, then run each mode that owns a changed
guard (for example `GAP_MODE=toolbar-visible PROBE_OUTPUT=<dir>` for the
toolbar guards). Check that the exit code is 0 and that the output has the
expected `GUARD` lines.

## Capture limitation

The apps capture both `window.contentView` and its superview. Ailoha's macOS
capture path uses `contentView.cacheDisplay`. At 900 x 700 and 1280 x 420,
both plain SwiftUI and Microsoft.SwiftUI can omit overflowing custom-label sidebar rows
from this capture even though AX exposes the rows. A title/system-image button
can draw where a custom HStack label does not. This does not establish a
Microsoft.SwiftUI-only runtime defect. The parent capture draws the detail content but can
still omit the custom-label sidebar.

To compare through Ailoha, inject the test shim and set `AILOHA_AGENT_PORT` to
an approved free port. This extends the probe lifetime to 60 seconds. Check
the listener PID and executable before every request. Never send requests to
a port after the owned probe exits or if another app owns it.

For the horizontal scroll pair, write captures and logs to `plain` and `dotnet`
directories with `GAP_MODE=hscroll`. Name the compiled plain binary so that it
does not collide with the `plain` directory on a case-insensitive disk. Run
`python3 tests/MicrosoftSwiftUI.MacProbe/measure-hscroll.py "$OUT"`. It checks that
both apps clip the 808-point tile row to the 300-point frame and that the
clipped pixels match exactly. It reads the backing scale from each capture's
logged view bounds. It checks only the first frame; it does not establish
scroll parity (dragging, deceleration, or indicator behavior).

For the font pair, write captures to `plain` and `dotnet` with `GAP_MODE=font`
and run `python3 tests/MicrosoftSwiftUI.MacProbe/measure-font.py PLAIN.png DOTNET.png`.
It crops each capture to its ink, checks that the two crops are identical, and
checks that the cascade row draws more Hangul ink than the regular row.
