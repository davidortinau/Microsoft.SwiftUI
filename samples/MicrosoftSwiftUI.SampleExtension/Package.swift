// swift-tools-version: 5.9
import PackageDescription

// A sample Swift extension for Microsoft.SwiftUI. It compiles against the built core framework
// (scripts/build-sample-extension.sh copies it to .core/), not against the core source.
let package = Package(
    name: "SwiftUISampleExtension",
    platforms: [.iOS("18.0"), .macOS("15.0")],
    products: [
        .library(name: "SwiftUISampleExtension", type: .dynamic, targets: ["SwiftUISampleExtension"])
    ],
    targets: [
        .binaryTarget(name: "MicrosoftSwiftUI", path: ".core/MicrosoftSwiftUI.xcframework"),
        .target(name: "SwiftUISampleExtension", dependencies: ["MicrosoftSwiftUI"])
    ]
)
