# Microsoft.SwiftUI beans slice

This experimental iOS simulator app uses the generated Microsoft.SwiftUI bindings.
It does not use the 0.1.x bridge (removed from this branch in .35). The list and edit screen use
BaristaNotes core services from a separate, read-only source checkout.

The app creates `swiftui-beans.db` in its own sandbox. It uses
`EnsureCreatedAsync` for this sample database; it does not replace the
BaristaNotes production migration check. Sample beans are added only when
**Add sample beans** is selected.

Set `BARISTA_NOTES_SOURCE` to the BaristaNotes checkout, then run from the
Microsoft.SwiftUI repository root:

```sh
export BARISTA_NOTES_SOURCE=/path/to/BaristaNotes
python3 -B -m unittest discover -s tools/swiftui -p 'test_*.py'
python3 tools/swiftui/generate.py --check
bash scripts/build-ios-simulator.sh
bash scripts/build-map.sh
dotnet build samples/MicrosoftSwiftUI.Beans/MicrosoftSwiftUI.Beans.csproj \
  -c Debug -r iossimulator-arm64
```

Install the resulting app on a booted iOS simulator:

```sh
xcrun simctl install booted \
  samples/MicrosoftSwiftUI.Beans/bin/Debug/net11.0-ios/iossimulator-arm64/MicrosoftSwiftUI.Beans.app
xcrun simctl launch booted com.microsoft.microsoftswiftui.beans.slice
```

## Generated MapKit slice

Select **Shop map** on the beans list. The locations are sample shops, not
stored business data. A pin tap calls C#, which toggles the selected ID and
writes it back to SwiftUI. A repeated tap or an empty-map tap clears the
selection. **Separate / overlap pins** changes the sample data; the last pin
in the array is on top at an overlap.

The `Map`, `MapPin`, and `MapCamera` definitions are in the module schema
`schemas/map.json`. They ship in the separate `Microsoft.SwiftUI.Map`
package (`src/Microsoft.SwiftUI.Map`, native framework
`MicrosoftSwiftUIMap`), so the core package does not link MapKit. Run
`python3 tools/swiftui/generate.py` after editing a schema. It generates
typed Objective-C records, array properties, callbacks and C# elements. A
module view draws itself through `MSUIRenderableNode`, so neither
`Runtime.swift` nor the core dispatch needs a new view-kind entry.

The map uses `MapReader` to place SwiftUI buttons above a SwiftUI `Map`.
Each pin has a 96 by 44 point rectangular hit target. This avoids a guessed
match for MapKit annotation hit areas. Empty taps go to the background map,
not the pin buttons. Pins must have unique IDs. Replace the pin array to
update positions; do not mutate a pin's coordinates in place.

Camera events carry the center, distance, heading, pitch, and viewport size.
The map suppresses unchanged camera events. A size change is `layout`; other
camera changes use `positionedByUser` to distinguish `user` from
`programmatic`. The first event is `initial`. This classification is checked
for this fixed-height list row, not the BaristaNotes parallax header.

To run the UI test, first install and launch the app at its beans list on an
existing simulator. Set `SIMULATOR_UDID` to that simulator's ID:

```sh
xcodegen generate --spec tests/MicrosoftSwiftUI.Beans.UITests/project.yml
xcodebuild test \
  -project tests/MicrosoftSwiftUI.Beans.UITests/BeansMapTests.xcodeproj \
  -scheme BeansMapTests -destination "id=$SIMULATOR_UDID" \
  -derivedDataPath .build/beans-map-tests/DerivedData \
  -parallel-testing-enabled NO
```

The same UI test can attach to the Release NativeAOT app. Build it with:

```sh
dotnet build samples/MicrosoftSwiftUI.Beans/MicrosoftSwiftUI.Beans.csproj \
  -c Release -r iossimulator-arm64 --no-restore \
  -p:PublishAot=true -p:_IsPublishing=true \
  -p:SuppressTrimAnalysisWarnings=false -p:TrimmerSingleWarn=false
```

This requires AOT restore assets. The prototype still has EF Core trim/AOT
warnings. A successful map callback does not clear these app-release warnings.
The map slice does not include geocoding, clustering, tile-error reporting,
or stored camera and selection state.

## Hot Reload and the reconciler

`ShopMapScreen` is a `Component`. Its `Body()` returns generated elements
from `Elements.g.cs`. After an event or a Hot Reload delta, the reconciler
compares the new tree with the mounted tree by key. It sets only changed
properties, creates only new keys, and replaces a child list only when it
changes. Native callbacks read the current handler at call time, so new and
edited lambdas apply without a rebind.

Run Hot Reload on the iOS simulator from `samples/MicrosoftSwiftUI.Beans`:

```sh
dotnet watch run --non-interactive --device "$SIMULATOR_UDID"
```

- Do not pass `-r iossimulator-arm64`. With a global RID, the project
  reference to `Microsoft.SwiftUI` has no matching metadata reference,
  and every library edit restarts the app.
- A schema default is a `SwiftUIDefaults` getter. After you edit a default,
  run the generator; the C# change hot reloads. The generator writes only
  changed files, because a rewritten binding file forces a restart.
  The Swift default changes only after a native rebuild.
- Hot Reload does not run a field initializer on a live component. Declare a
  new state field without an initializer, or initialize it lazily (`??=`).
- Do not use accessibility automation (XCUITest, accessibility tap or find)
  on an app that `dotnet watch` launched. The console pipe fills with
  accessibility logs and the app stops. Use coordinate taps, screenshots,
  and logs. Run the UI tests on a normal launch. On a physical device, short
  `HotReloadAttachTests` runs (attach, tap, screenshot; no launch) worked.
- macOS is not supported. The new runtime is iOS only (simulator and device).

### Physical iOS device

`scripts/build-ios-simulator.sh` puts the simulator and device slices in
the xcframework. Set `MSUI_SKIP_DEVICE=1` for a simulator-only build. A
successful run removes its `.build/swiftui/build.*` scratch directory
and keeps only the newest earlier framework as
`MicrosoftSwiftUI.previous.xcframework`; a failed run keeps its scratch
directory. Give
the signing values and a prototype bundle ID on the command line:

```sh
dotnet build -c Debug -r ios-arm64 -p:ApplicationId=$BUNDLE_ID \
    -p:CodesignKey=$CERT_SHA1 -p:CodesignProvision=$PROFILE_UUID
```

For Release NativeAOT, restore with `-r ios-arm64 -p:Configuration=Release
-p:PublishAot=true -p:_IsPublishing=true`, then build with the same values and
`--no-restore`. Install with `xcrun devicectl device install app`.

For Hot Reload on a device:

- `dotnet watch run --device $UDID` builds for the simulator RID. Add
  `--property:RuntimeIdentifier=ios-arm64` (not `-r`).
- The csproj sets `Registrar=partial-static` and `MtouchLink=None` for Debug
  `ios-arm64`. Hot Reload does not accept the `trimmable-static` registrar,
  and the startup hook calls `Environment.GetCommandLineArgs()`, which the
  trimmer removes. The partial-static registrar code references `CIFilter`,
  so the project links CoreImage. After you change these settings, delete
  the `ios-arm64` Debug `bin` and `obj` folders: an incremental build keeps
  the trimmed `System.Private.CoreLib.dll`.
- Set `TEST_RUNNER_BEANS_BUNDLE_ID` for the UI tests when the app uses a
  bundle ID other than `com.microsoft.microsoftswiftui.beans.slice`.

## Declarative screens and keyed children

`BeansScreen` is a `Component` for the list and the bean detail/edit page.
Events call `SetState`, and the reconciler patches the mounted tree.
`ComponentHost` mounts a child component (the shop map) inside a parent tree.
The list can sort A to Z or Z to A, add a bean, and delete a bean. It uses
the real EF/SQLite `BeanStore` with no schema change.

Children with keys use a keyed diff. The diff inserts new keys, removes old
keys, and moves kept keys with the fewest moves (longest increasing
subsequence). A kept key keeps its native node and its state. The app writes
one `MSUI_KEYED` log line for each changed child list.

The generator stops when two schema properties produce the same
`SwiftUIDefaults` member name.

A `.buttonStyle(.plain)` button gets taps only on its drawn content. The
schema sets `.contentShape(Rectangle())` on each label child, so a tap on the
empty part of a bean row opens the bean. A text-only button still gets taps
only on its text.

Run the list journey (sort, add, edit, save, cold restart, delete) with the
same `xcodebuild test` command and
`-only-testing:BeansMapTests/BeansListTests`. Keep the database small: the
test reads only the rows on screen in the lazy list.

The prototype does not yet include ratings, recipes, bags, shot history, or
the complete BaristaNotes UI. It is not a migration or parity claim.
