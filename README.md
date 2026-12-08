# Microsoft.SwiftUI.Next

SwiftUI Next lets a pure .NET app on `net11.0-ios` and `net11.0-macos` describe its
UI in C# and show it as real SwiftUI views. It has no MAUI project or package
dependency.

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
- `src/Microsoft.SwiftUI.Next`: the C# package (elements, reconciler,
  `NextApplication.Run`).
- `samples/SwiftUINext.*` and `tests/SwiftUINext.*.UITests`: sample apps and
  their XCUITest suites.

## Build

```bash
bash scripts/build-next-ios-simulator.sh
dotnet build samples/SwiftUINext.Settings -f net11.0-ios -p:NuGetAudit=false
python3 -m unittest discover -s tools/swiftui-next -q
```

To make a package, use `bash scripts/pack-next.sh <version> <output-directory>`.
It builds the iOS device, iOS simulator and macOS slices and makes a full rebuild.
Then it checks that each `resources.zip` has all three slices. The pack fails if
the framework has fewer slices (for example, after a `NEXT_SKIP_DEVICE=1` build).

## Use

```csharp
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

NextApplication.Run(root);
```

`root` is a `Component` whose `Body()` returns elements. The reconciler keeps
the native node of each keyed element and updates only changed properties.

The 0.1.x bridge (`Microsoft.SwiftUI`, `native/MicrosoftSwiftUIShim`) is not on
this branch. Its released packages stay as they are.
