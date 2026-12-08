// swift-tools-version: 5.9
import PackageDescription

// A sample Swift extension for SwiftUI Next. It compiles against the built core framework
// (scripts/build-next-sample-extension.sh copies it to .core/), not against the core source.
let package = Package(
    name: "NextSampleExtension",
    platforms: [.iOS("18.0"), .macOS("15.0")],
    products: [
        .library(name: "NextSampleExtension", type: .dynamic, targets: ["NextSampleExtension"])
    ],
    targets: [
        .binaryTarget(name: "MicrosoftSwiftUINext", path: ".core/MicrosoftSwiftUINext.xcframework"),
        .target(name: "NextSampleExtension", dependencies: ["MicrosoftSwiftUINext"])
    ]
)
