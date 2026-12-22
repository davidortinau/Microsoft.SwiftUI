# Changelog

## 0.2.0

### Names

The migration name "Next" is gone from everything an app sees. Source break for every app:

- Assemblies and namespaces: `Microsoft.SwiftUI.Next` is now `Microsoft.SwiftUI`
  (`Microsoft.SwiftUI.Elements`, `Microsoft.SwiftUI.Native`), and
  `Microsoft.SwiftUI.Next.Map` is now `Microsoft.SwiftUI.Map`. The package IDs do not change.
- Types: the `Next` prefix is now `SwiftUI`: `SwiftUIApplication.Run`, `SwiftUIScenePhase`,
  `SwiftUIDiagnostics`, `SwiftUIExtensions`, `SwiftUILocalization`, `SwiftUIScrollAction`,
  `SwiftUIDefaults`.
- Native frameworks: `MicrosoftSwiftUINext.framework` is now `MicrosoftSwiftUI.framework`
  (`MicrosoftSwiftUIMap.framework`), and the Objective-C classes have the prefix `MSUI`
  (was `NXT`). A Swift extension imports `MicrosoftSwiftUI`.
- Analyzer IDs: `NEXT1001`-`NEXT1004` are now `MSUI1001`-`MSUI1004`.
- Log markers and environment variables: `NEXT_...` and `SWIFTUINEXT_...` are now `MSUI_...`.
- Repository: `schemas/views.json` and `schemas/map.json`, `tools/swiftui/generate.py`,
  `scripts/pack.sh`, `scripts/build-ios-simulator.sh`, `scripts/build-map.sh`.

### Added

- `ArrangementView` (SwiftUI `ArrangementView`, iOS 27.1 and macOS 27.1): primary and secondary
  content that the system places for the device, for example on the two sides of the hinge of a
  foldable iPhone. `Style` is `automatic`, `split` or `overlay`, with `Axes`. On an earlier
  system the two children are side by side.
- `.SplitArrangementLayoutRatio` (one share, or the least, preferred and greatest share for each
  axis), `.SplitArrangementLayoutSize` and `.OverlayArrangementEdge`
  for the parts of an `ArrangementView`.
- `.PresentationBackgroundInteraction` for a sheet whose background stays usable.
- `.OnHingeChange` (iOS 27.1 and macOS 27.1): the device hinge's status, `closed`,
  `partiallyOpen` or `fullyOpen`, each time it changes.
- `.PresentationCompactAdaptation` with `PresentationAdaptation`: a sheet that stays a sheet in a
  compact height.
- `Label` with a title and child views as its icon.
- `TextImage`: a short text drawn as a template image, for a toolbar button with no symbol.
- `.OnScrollDirectionChange`: which way the person scrolls, once each time it changes.
- `.SafeAreaInset` with `VerticalEdge`: views along the top or bottom edge that a scroll view's
  content scrolls behind.

### Fixed

- `PhotosPicker.Style` accepts `"automatic"` at run time, as the analyzer already did: it was
  reported as an unknown value. A test now compares the analyzer's closed values with the
  schema's.

### Package IDs

- The core package ID is now `Microsoft.SwiftUI` (was `Microsoft.SwiftUI.Next`).
  The Map package ID is now `Microsoft.SwiftUI.Map` (was `Microsoft.SwiftUI.Next.Map`).
  Assembly names and namespaces follow them (see Names).
- The first released version is `0.2.0`. It replaces the 0.1.x node bridge that
  used the `Microsoft.SwiftUI` ID, and it is not source compatible with 0.1.x.
  Apps that pin a 0.1.x version are not affected. Builds named `0.2.0-next.*` and
  `0.2.0-local.*` were local builds for SentenceStudio and are not published.

### Microsoft.SwiftUI.Next.Map

Source breaks (since 0.2.0-next.20261208.45):

- `Map.CameraChanged` changed from `Action<NXTMapCamera>` to
  `Action<MapCameraUpdateContext>`. The context has the same shape as SwiftUI
  `MapCameraUpdateContext`: `Camera` (`MapCamera`: `CenterCoordinate`,
  `Distance`, `Heading`, `Pitch`), `Region` (`MKCoordinateRegion`) and `Rect`
  (`MKMapRect`). `Reason`, `Width` and `Height` are Next-only members; SwiftUI
  does not have them.
  - Before: `camera.Latitude`, `camera.Longitude`, `camera.RegionLatitudeSpan`.
  - After: `context.Camera.CenterCoordinate.Latitude`,
    `context.Region.Span.LatitudeDelta`, `context.Rect.Origin.X`.
- `MapCamera` is now the SwiftUI `MapCamera` shape. The flat members
  (`Reason`, `Latitude`, `Longitude`, `Width`, `Height`, `Region*`) moved to
  `MapCameraUpdateContext`.
- The schema event `cameraEnded` is now `cameraChanged`.
- The internal enum helper class `NextModuleEnumSpecs` is now named for its
  module (`NextMapEnumSpecs`).

Behavior:

- `CameraChanged` now sends every `onMapCameraChange` callback, the same as
  plain SwiftUI. At first layout, plain SwiftUI and Next both send 2 events
  with the same camera. Before, Next removed the duplicate and sent 1.
