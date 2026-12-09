# Microsoft.SwiftUI

SwiftUI Next (package `Microsoft.SwiftUI`) lets a pure .NET app on `net11.0-ios` and `net11.0-macos` describe its
UI in C# and show it as real SwiftUI views. It has no MAUI project or package
dependency.

## Packages

| Package | Assembly and namespace | Contents |
|---|---|---|
| `Microsoft.SwiftUI` | `Microsoft.SwiftUI.Next` | Elements, reconciler, `NextApplication.Run`, analyzers |
| `Microsoft.SwiftUI.Map` | `Microsoft.SwiftUI.Next.Map` | SwiftUI MapKit `Map` views |

```xml
<PackageReference Include="Microsoft.SwiftUI" Version="0.2.0-preview.1" />
<PackageReference Include="Microsoft.SwiftUI.Map" Version="0.2.0-preview.1" />
```

`Microsoft.SwiftUI.Map` needs the same `Microsoft.SwiftUI` version. The 0.2
packages are previews. Version 0.2.0 replaces the 0.1.x node bridge that used the
`Microsoft.SwiftUI` package ID. It is not source compatible with 0.1.x. An app
that needs the 0.1.x bridge must pin its 0.1.x version.

## Design rule

The specification is plain SwiftUI. Next provides SwiftUI views and modifiers
1:1 from the schema. It adds no behavior that plain SwiftUI does not have: no
added hit shapes, gesture layers, or tap forwarding. A C# app gets the same
result as the same SwiftUI code written in Swift. To check a behavior, compare
Next with a plain SwiftUI probe at the same spot.

## Layout

- `schemas/next-views.json`: the view schema. Each view has its properties and
  its SwiftUI body.
- `tools/swiftui-next/generate.py`: generates the Swift views, the
  Objective-C binding, and the C# elements from the schema. Run
  `python3 tools/swiftui-next/generate.py` after a schema change, and
  `python3 tools/swiftui-next/generate.py --check` to make sure that the
  generated files are current.
- `native/MicrosoftSwiftUINext`: the Swift package (generated `Views.g.swift`
  and the hand-written `Runtime.swift`).
- `src/Microsoft.SwiftUI.Next`: the C# library of the `Microsoft.SwiftUI` package (elements, reconciler,
  `NextApplication.Run`).
- `samples/SwiftUINext.*` and `tests/SwiftUINext.*.UITests`: sample apps and
  their XCUITest suites.

For a partial C# member-name collision, keep the SwiftUI modifier name. The
generator records the affected views in `hiddenOn` and adds an XML remark
that the property hides the method on those views. Use that property there.
For a full collision on every view, use the `With` prefix (`withAccessibilityHidden`
in the schema, `WithAccessibilityHidden` in C#). Keep the original SwiftUI
signature and body.

## Build

```bash
bash scripts/build-next-ios-simulator.sh
dotnet build samples/SwiftUINext.Settings -f net11.0-ios -p:NuGetAudit=false
python3 -m unittest discover -s tools/swiftui-next -q
```

`build-next-ios-simulator.sh` (and so `pack-next.sh`) runs `generate.py --check`
and `swift test` for the native spec parser tests before it archives.

To make the packages, use `bash scripts/pack-next.sh <version> <output-directory>`.
It makes `Microsoft.SwiftUI` and `Microsoft.SwiftUI.Map` (the MapKit
views, from `schemas/next-map.json`). The Map package needs the same core version.
It builds the iOS device, iOS simulator and macOS slices and makes a full rebuild.
Then it checks that each `resources.zip` has all three slices. The pack fails if
the framework has fewer slices (for example, after a `NEXT_SKIP_DEVICE=1` build).

Both libraries are `IsTrimmable` and `IsAotCompatible`. `src/TrimAotWarnings.props`
makes every trim and AOT analyzer warning (IL2xxx, IL3xxx) an error, so a build or
pack with a new trim or AOT warning fails.

## Use

```csharp
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

NextApplication.Run(() => new MyScreen());
```

`MyScreen` is a `Component` whose `Body()` returns elements. `Run` makes and
mounts the component inside an autorelease pool that drains before the app run
loop starts, so native views made at startup are released normally. AppKit drains
an autorelease pool only once per event-loop iteration, and `Main` runs before the
first iteration. Do not make the component in `Main` and pass `component.Root` to `Run`: the
references autoreleased in `Main` are never drained. The reconciler keeps
the native node of each keyed element and updates only changed properties.

On macOS, build one RID per app (`-r osx-arm64`, or set `RuntimeIdentifier` in the
project; the sample uses the RID of the host .NET SDK, `osx-arm64` or `osx-x64`). In a universal Release build the SDK signs only the
merged app. The per-RID apps under `osx-arm64/` and `osx-x64/` are unsigned
intermediates, and the OS stops them with SIGKILL.

For a scene's default window size, use the generic C# content adapter:

```csharp
NextApplication.Run(new WindowGroup<MyScreen>(() => new MyScreen())
    .DefaultSize(width: 1120, height: 680));
```

This calls SwiftUI's scene `defaultSize(width:height:)`. It does not force the
window size during later resizing or state restoration. Existing `Run` overloads
remain available. The adapter represents one WindowGroup, not a general scene builder.

`.Help("Description")` uses SwiftUI's verbatim Text help hint and macOS tooltip.
`.ScaleEffect(1.5)` scales both axes uniformly: a positional value is SwiftUI's
`scaleEffect(_ s:)` and sets x and y, never only x. `.ScaleEffect(x: -1)` mirrors
horizontally around the center. Set `y` or pass a
`UnitPoint` anchor for other native SwiftUI scale transforms. Scale coordinates
and anchors must be finite. Zero and negative window default sizes remain
legal; SwiftUI clamps them to the window's content limits.

Use `.ToolbarVisibility(Visibility.Visible, ToolbarPlacement.WindowToolbar)`
for macOS window chrome. `NavigationBar`, `TabBar`, and `BottomBar` are unavailable
on macOS, as in plain SwiftUI. C# platform analysis warns on those constants;
the modifier also throws `PlatformNotSupportedException` at runtime. `WindowToolbar`
is macOS-only and throws on iOS. These values no longer fall back to `Automatic`
on the wrong system. Guard shared calls with `OperatingSystem.IsIOS()` or
`OperatingSystem.IsMacOS()`.

Use `.LabelsHidden()` on a control or its container to hide separate native
control labels. For example, it removes the label column of a macOS Form with
TextField and SecureField rows. Keep meaningful field labels: SwiftUI uses
them for accessibility even when they are not drawn.

Use `.AllowsHitTesting(false)` on a decorative view in front of controls so
taps and drags reach the views behind it, as SwiftUI `allowsHitTesting(_:)` does.

Use `.WithAccessibilityHidden(hidden)` for an explicit SwiftUI
`accessibilityHidden(_:)` modifier. The `With` prefix avoids the existing
`AccessibilityHidden` property on every view. Use
`.AccessibilityAddTraits(AccessibilityTraits.IsModal)` for the native modal
trait. The current traits adapter supports `None` and `IsModal`. Hide background
content from accessibility when presenting a custom modal; these modifiers do
not hide that content visually.

`.WithAccessibilityHidden(false)` emits plain SwiftUI
`accessibilityHidden(false)`. This can make a Spacer an empty AX element.
It is not the same as the existing `AccessibilityHidden = false` property:
that default uses `isEnabled` to leave the view unchanged.

`OnLongPressGesture(perform, onPressingChanged, minimumDuration: 0.5,
maximumDistance: 10)` forwards to SwiftUI's long-press modifier. C# puts the
required callbacks before the optional duration (seconds) and distance (points).
An overload without `onPressingChanged` uses SwiftUI's nil press callback.

Apply `.PresentationBackground(ShapeStyle)` to a `Sheet` destination to set
the native sheet background. A child `.Background(...)` is a different modifier.

Use `.Transition(AnyTransition.Move(TransitionEdge.Bottom).Combined(AnyTransition.Opacity))`
on app-owned conditional content and `.Animation(Animation.Linear(0.3), value)`
on its container. The generic value adapter uses C# equality, not hash codes or
string representations. Use immutable values. SwiftUI calls `Equals` during its
update; the comparison must be pure and must not throw. Pass a null animation to disable
animation for that value. Animation values also support delay, speed, and repetition.

`Font.CTFont("Neucha", 28, "AppleSDGothicNeo-Bold")` mirrors SwiftUI's
`Font(CTFont)` for a font descriptor with the name and size and an optional
`kCTFontCascadeListAttribute` list. Characters that the main font cannot draw use
the cascade fonts in order. `Bold()` and `Weight(...)` do not change the cascade
faces, so to draw bold fallback characters, put the bold face in the list.
If the main font has only one face, such as Neucha, they do not change its
glyphs either.
Names must not be blank or contain `:`, `,` or `;`.

`new LinearGradient(colors, UnitPoint.Leading, UnitPoint.Trailing)` converts to
`ShapeStyle` for `Shape.Fill`, `Background`, and `ForegroundStyle`. An overload
accepts `GradientStop[]` for explicit color locations.
Package compatibility: the redundant public `Background(LinearGradient)` overload
was removed. Source callers use the `ShapeStyle` conversion. Packages built
against that overload must be rebuilt for the next package version.

`DatePickerBinding.Create(key, title, selection, changed, minimum, maximum,
displayedComponents)` adapts a `DateTimeOffset` value and change callback to
SwiftUI's `Binding<Date>`. Bounds are optional and inclusive. Use
`.DatePickerStyle(DatePickerStyle.Graphical)` to select a native style. The
generated `DatePicker` also exposes the underlying Unix-second values. Callbacks
use the local UTC offset. Inverted bounds throw `ArgumentException`; nonfinite
Unix-second values throw `ArgumentOutOfRangeException`. Double precision can
round subsecond values.

The `.Toolbar(...)` modifier accepts ordered `ToolbarItem`, `ToolbarItemGroup`,
and `ToolbarSpacer` elements. For a keyboard accessory, set `Placement = "keyboard"`.
Known runtime gap on iOS 26.5: the managed host can omit keyboard-button
accessibility IDs and expose a disabled image instead of the enabled button.
Plain SwiftUI and a native Swift host using the same Next framework expose the
buttons. Pixel parity does not establish accessibility parity. The unskipped
`KeyboardAccessibilityTests` regression gate records this difference.
Group children are views, so a `Spacer` can separate buttons inside a group.
`ToolbarSpacer` is toolbar content, not a view, and requires iOS or macOS 26.
The managed toolbar modifier rejects null and non-toolbar elements with
`ArgumentException`. Unsupported `ToolbarSpacer` calls throw
`PlatformNotSupportedException` before calling Swift.
The existing `Toolbar` container retains its item-only API.

`Button.Role` also accepts `"close"` and `"confirm"` on iOS/macOS 26 or later.
These roles throw `PlatformNotSupportedException` on earlier systems. Unknown
role strings throw `ArgumentException`; null throws `ArgumentNullException`.
These map to SwiftUI's roles; actions remain app-owned. Use on an older OS
fails immediately, rather than silently dropping the role.
Custom `ButtonStyle` configurations preserve both roles.

`TextEditor` applies its accessibility label and identifier to the editable
control before its hidden placeholder overlay. An empty editor exposes one
editable accessibility element, not an extra text element with the same ID.

The 0.1.x bridge (`Microsoft.SwiftUI`, `native/MicrosoftSwiftUIShim`) is not on
this branch. Its released packages stay as they are.
