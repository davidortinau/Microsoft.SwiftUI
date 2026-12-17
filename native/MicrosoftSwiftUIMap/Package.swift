// swift-tools-version: 5.9
import PackageDescription

// The Map module of Microsoft.SwiftUI (MapKit). Its views come from schemas/map.json. It compiles against
// the built core framework (scripts/build-map.sh copies it to .core/), so the core does not link MapKit.
let package = Package(
    name: "MicrosoftSwiftUIMap",
    platforms: [.iOS("18.0"), .macOS("15.0")],
    products: [
        .library(name: "MicrosoftSwiftUIMap", type: .dynamic, targets: ["MicrosoftSwiftUIMap"])
    ],
    targets: [
        .binaryTarget(name: "MicrosoftSwiftUI", path: ".core/MicrosoftSwiftUI.xcframework"),
        .target(name: "MicrosoftSwiftUIMap", dependencies: ["MicrosoftSwiftUI"])
    ]
)
