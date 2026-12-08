// swift-tools-version: 5.9
import PackageDescription

// The Map module of SwiftUI Next (MapKit). Its views come from schemas/next-map.json. It compiles against
// the built core framework (scripts/build-next-map.sh copies it to .core/), so the core does not link MapKit.
let package = Package(
    name: "MicrosoftSwiftUINextMap",
    platforms: [.iOS("18.0"), .macOS("15.0")],
    products: [
        .library(name: "MicrosoftSwiftUINextMap", type: .dynamic, targets: ["MicrosoftSwiftUINextMap"])
    ],
    targets: [
        .binaryTarget(name: "MicrosoftSwiftUINext", path: ".core/MicrosoftSwiftUINext.xcframework"),
        .target(name: "MicrosoftSwiftUINextMap", dependencies: ["MicrosoftSwiftUINext"])
    ]
)
