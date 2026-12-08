# Runtime regression probes

Run on an iPhone 17 Pro simulator (402-point width, 3x scale). Use a dedicated
simulator; these probes use bundle IDs `com.next.gaps.plain` and `com.next.gaps.next`.
Build the native framework first. The pixel check requires Python Pillow.

From the repository root, set `DEVICE` to the simulator UDID and `OUT` to a new
absolute scratch directory. Then run:

```bash
mkdir -p "$OUT/Plain.app"
cp tests/SwiftUINext.AnimationProbe/Info.plist "$OUT/Plain.app/Info.plist"
/usr/libexec/PlistBuddy -c 'Add :CFBundleIdentifier string com.next.gaps.plain' "$OUT/Plain.app/Info.plist"
/usr/libexec/PlistBuddy -c 'Add :CFBundleExecutable string Plain' "$OUT/Plain.app/Info.plist"
/usr/libexec/PlistBuddy -c 'Add :CFBundlePackageType string APPL' "$OUT/Plain.app/Info.plist"
xcrun swiftc tests/SwiftUINext.AnimationProbe/{Plain.swift,DatePickerPlain.swift,ToolbarPlain.swift,ButtonRolePlain.swift,EditorPlain.swift,GradientPlain.swift,RuntimeApiPlain.swift} -parse-as-library \
  -target arm64-apple-ios18.0-simulator -sdk "$(xcrun --sdk iphonesimulator --show-sdk-path)" \
  -o "$OUT/Plain.app/Plain"
codesign --force --sign - "$OUT/Plain.app"
dotnet build tests/SwiftUINext.AnimationProbe/AnimationProbe.csproj -t:Rebuild
xcrun simctl install "$DEVICE" "$OUT/Plain.app"
xcrun simctl install "$DEVICE" tests/SwiftUINext.AnimationProbe/bin/Debug/net11.0-ios/iossimulator-arm64/AnimationProbe.app
cp tests/SwiftUINext.AnimationProbe/{project.yml,AnimationTests.swift,DatePickerTests.swift,ToolbarTests.swift,ButtonRoleTests.swift,EditorTests.swift,GradientTests.swift,RuntimeApiTests.swift} "$OUT/"
xcodegen generate --spec "$OUT/project.yml" --project "$OUT"
xcodebuild test -project "$OUT/AnimationTests.xcodeproj" -scheme AnimationTests \
  -destination "platform=iOS Simulator,id=$DEVICE" -collect-test-diagnostics never \
  -resultBundlePath "$OUT/result.xcresult"
xcrun xcresulttool export attachments --path "$OUT/result.xcresult" --output-path "$OUT/screenshots"
python3 tests/SwiftUINext.AnimationProbe/measure.py "$OUT/screenshots"
python3 tests/SwiftUINext.AnimationProbe/measure-date.py "$OUT/screenshots"
python3 tests/SwiftUINext.AnimationProbe/measure-toolbar.py "$OUT/screenshots"
python3 tests/SwiftUINext.AnimationProbe/measure-trailing.py "$OUT/screenshots"
python3 tests/SwiftUINext.AnimationProbe/measure-roles.py "$OUT/screenshots"
python3 tests/SwiftUINext.AnimationProbe/measure-editor.py "$OUT/screenshots"
python3 tests/SwiftUINext.AnimationProbe/measure-gradient.py "$OUT/screenshots"
python3 tests/SwiftUINext.AnimationProbe/measure-api.py "$OUT/screenshots"
```

In one main-thread callback, the app changes the offset and sets the animation
value from 2 to 3 to 2. Both apps must jump, not animate. The C# values are distinct
immutable objects with the same hash. A forced collection also checks that the
native comparison retains its managed values.

The DatePicker tests compare silent rejection with rejection that changes other
state. The latter must restore the app's date. Both screenshots must match plain
SwiftUI exactly. The managed checks cover local date and UTC offset in Tokyo,
inverted ranges in the factory and both property orders, and nonfinite values.

On iOS 26, the toolbar test checks focus, two managed actions, and keyboard
dismissal. It uses plain SwiftUI's measured button coordinates because XCTest
does not expose Next's accessory buttons. The pixel check compares the accessory
before and after the first action; this does not establish accessibility parity.
The trailing-X variant uses a group containing Spacer then an icon-only button.
It checks trailing placement, persistence after rerender, and dismissal.

The button-role probe uses close and confirm roles in a navigation toolbar and
checks that each action remains app-owned. A role-reporting custom ButtonStyle
also checks that configuration.Role is preserved for both roles and for no role.

The editor probes check placeholder and explicit labels while empty, filled,
and cleared, followed by real typing. Only the editable TextView can carry the
editor identifier; the hidden placeholder cannot add a StaticText with that ID.

The gradient pair covers fill, background, and foregroundStyle before and after
reversing endpoints. Background relies on conversion to ShapeStyle, not on a
gradient-specific overload.

The remaining API probes use long press (hold and short tap), sheet presentation
background (including a live color change), and app-owned insertion/removal
transitions. Thus every gap has a committed running use.
