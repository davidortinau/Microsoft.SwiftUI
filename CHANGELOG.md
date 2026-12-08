# Changelog

## Unreleased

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
