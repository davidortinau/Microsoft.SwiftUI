# SwiftUI Next beans slice

This experimental iOS simulator app uses the generated SwiftUI Next bindings.
It does not change the existing 0.1.x bridge. The list and edit screen use
BaristaNotes core services from a separate, read-only source checkout.

The app creates `swiftui-next-beans.db` in its own sandbox. It uses
`EnsureCreatedAsync` for this sample database; it does not replace the
BaristaNotes production migration check. Sample beans are added only when
**Add sample beans** is selected.

Set `BARISTA_NOTES_SOURCE` to the BaristaNotes checkout, then run from the
Microsoft.SwiftUI repository root:

```sh
export BARISTA_NOTES_SOURCE=/path/to/BaristaNotes
python3 -B -m unittest discover -s tools/swiftui-next -p 'test_*.py'
python3 tools/swiftui-next/generate.py --check
bash scripts/build-next-ios-simulator.sh
dotnet build samples/SwiftUINext.Beans/SwiftUINext.Beans.csproj \
  -c Debug -r iossimulator-arm64
```

Install the resulting app on a booted iOS simulator:

```sh
xcrun simctl install booted \
  samples/SwiftUINext.Beans/bin/Debug/net11.0-ios/iossimulator-arm64/SwiftUINext.Beans.app
xcrun simctl launch booted com.microsoft.swiftuinext.beans.slice
```

The prototype does not yet include ratings, recipes, bags, shot history, or
the complete BaristaNotes UI. It is not a migration or parity claim.
