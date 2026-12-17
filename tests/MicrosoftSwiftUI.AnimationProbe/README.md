# Runtime regression probes

Run on an iPhone 17 Pro simulator (402-point width, 3x scale). Use a dedicated
simulator; these probes use bundle IDs `com.msui.gaps.plain` and `com.msui.gaps.dotnet`.
Build the native framework first. The pixel check requires Python Pillow.

From the repository root, set `DEVICE` to the simulator UDID and `OUT` to a new
absolute scratch directory. Then run:

```bash
mkdir -p "$OUT/Plain.app"
cp tests/MicrosoftSwiftUI.AnimationProbe/Info.plist "$OUT/Plain.app/Info.plist"
/usr/libexec/PlistBuddy -c 'Add :CFBundleIdentifier string com.msui.gaps.plain' "$OUT/Plain.app/Info.plist"
/usr/libexec/PlistBuddy -c 'Add :CFBundleExecutable string Plain' "$OUT/Plain.app/Info.plist"
/usr/libexec/PlistBuddy -c 'Add :CFBundlePackageType string APPL' "$OUT/Plain.app/Info.plist"
xcrun swiftc tests/MicrosoftSwiftUI.AnimationProbe/{Plain.swift,DatePickerPlain.swift,ToolbarPlain.swift,ButtonRolePlain.swift,EditorPlain.swift,GradientPlain.swift,RuntimeApiPlain.swift,HitTestingPlain.swift} -parse-as-library \
  -target arm64-apple-ios18.0-simulator -sdk "$(xcrun --sdk iphonesimulator --show-sdk-path)" \
  -o "$OUT/Plain.app/Plain"
codesign --force --sign - "$OUT/Plain.app"
dotnet build tests/MicrosoftSwiftUI.AnimationProbe/AnimationProbe.csproj -t:Rebuild
xcrun simctl install "$DEVICE" "$OUT/Plain.app"
xcrun simctl install "$DEVICE" tests/MicrosoftSwiftUI.AnimationProbe/bin/Debug/net11.0-ios/iossimulator-arm64/AnimationProbe.app
cp tests/MicrosoftSwiftUI.AnimationProbe/{project.yml,AnimationTests.swift,DatePickerTests.swift,ToolbarTests.swift,ButtonRoleTests.swift,EditorTests.swift,GradientTests.swift,RuntimeApiTests.swift,KeyboardAccessibilityTests.swift,HitTestingTests.swift} "$OUT/"
xcodegen generate --spec "$OUT/project.yml" --project "$OUT"
xcodebuild test -project "$OUT/AnimationTests.xcodeproj" -scheme AnimationTests \
  -destination "platform=iOS Simulator,id=$DEVICE" -collect-test-diagnostics never \
  -resultBundlePath "$OUT/result.xcresult"
xcrun xcresulttool export attachments --path "$OUT/result.xcresult" --output-path "$OUT/screenshots"
python3 tests/MicrosoftSwiftUI.AnimationProbe/measure.py "$OUT/screenshots"
python3 tests/MicrosoftSwiftUI.AnimationProbe/measure-date.py "$OUT/screenshots"
python3 tests/MicrosoftSwiftUI.AnimationProbe/measure-toolbar.py "$OUT/screenshots"
python3 tests/MicrosoftSwiftUI.AnimationProbe/measure-trailing.py "$OUT/screenshots"
python3 tests/MicrosoftSwiftUI.AnimationProbe/measure-roles.py "$OUT/screenshots"
python3 tests/MicrosoftSwiftUI.AnimationProbe/measure-editor.py "$OUT/screenshots"
python3 tests/MicrosoftSwiftUI.AnimationProbe/measure-gradient.py "$OUT/screenshots"
python3 tests/MicrosoftSwiftUI.AnimationProbe/measure-api.py "$OUT/screenshots"
```

The full command runs 17 tests. It currently exits 65 with one expected failure:
`KeyboardAccessibilityTests/testTrailingButtonNameStateAndAction`. Keep this
test enabled. To run the other 16 tests separately, add
`-skip-testing:AnimationTests/KeyboardAccessibilityTests` and use a different
result bundle path. That passing subset does not establish keyboard AX parity.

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
does not expose Microsoft.SwiftUI's accessory buttons. The pixel check compares the accessory
after focus, Left, and Right, then the content after Done. This does not establish
accessibility parity.
The trailing-X variant uses a group containing Spacer then an icon-only button.
It checks trailing placement, persistence after rerender, and dismissal.
The action must also increment the app-owned Closed counter. The trailing-X
pixel gate allows at most 64 changed pixels with channel deltas no greater than
1: another iOS 26.5 simulator produced 49 one-level glass halo differences.
The dark X bounds must still match exactly.

`KeyboardAccessibilityTests/testTrailingButtonNameStateAndAction` is the
unskipped accessibility gate. It queries each app's own `done` button and checks
its label, enabled state, and action. It currently fails on Microsoft.SwiftUI's missing ID;
the coordinate-based pixel test is not a substitute for this gate.

`ToolbarTests/testManagedValidation` also runs on iOS 18.5. It checks invalid
toolbar content and role strings, and requires managed exceptions for close,
confirm, and ToolbarSpacer before iOS 26. No unsupported native view is mounted.

The button-role probe uses close and confirm roles in a navigation toolbar and
checks that each action remains app-owned. A role-reporting custom ButtonStyle
also checks that configuration.Role is preserved for both roles and for no role.
Labels are compared exactly, so `role=close` cannot pass as no role. Role
screenshots wait 0.5 seconds for the launch or state-change rendering to settle.

The editor probes check placeholder and explicit labels while empty, filled,
and cleared, followed by real typing. Only the editable TextView can carry the
editor identifier; the hidden placeholder cannot add a StaticText with that ID.

The gradient pair covers fill, background, and foregroundStyle before and after
reversing endpoints. Background relies on conversion to ShapeStyle, not on a
gradient-specific overload.

The remaining API probes use long press (hold and short tap), sheet presentation
background (including a live color change), and app-owned insertion/removal
transitions. Thus every gap has a committed running use.
The sheet XCTest checks red and blue channel dominance, not only labels.
The transition fixture delays its state change by two seconds, then animates
for four seconds. The test samples a point ten points below the final toast
bounds. A partially opaque blue pixel there proves the move transition runs;
SwiftUI's default opacity insertion alone cannot pass. All mid-animation
screenshots are retained. The final screenshots still have a paired pixel gate.
