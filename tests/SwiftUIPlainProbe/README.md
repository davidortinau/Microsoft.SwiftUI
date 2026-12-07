# Plain SwiftUI probe

This app is the reference for SwiftUI Next parity tests. It uses only plain SwiftUI, with no
Next runtime and no added modifiers. The Next tests compare their results to the results of
this app at the same spots (for example `PLAIN_HIT`, `PLAIN_SPELL`, `PLAIN_LISTROW`, `ORDER`).

```bash
cd tests/SwiftUIPlainProbe
xcodegen -q
xcodebuild test -project PlainProbe.xcodeproj -scheme PlainProbe \
  -destination 'platform=iOS Simulator,name=iPhone 17 Pro' \
  -only-testing:PlainProbeTests/PlainProbeTests/test4HitShapes
```

Each test prints its measurements to the test log. Each test case selects an app mode with the
`-Probe <mode>` launch argument (see `Root` in `App/App.swift`).
