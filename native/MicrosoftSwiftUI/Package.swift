// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "MicrosoftSwiftUI",
    platforms: [.iOS("18.0"), .macOS("15.0")],
    products: [
        .library(name: "MicrosoftSwiftUI", type: .dynamic, targets: ["MicrosoftSwiftUI"])
    ],
    targets: [
        .target(name: "MicrosoftSwiftUI"),
        .testTarget(name: "MicrosoftSwiftUITests", dependencies: ["MicrosoftSwiftUI"])
    ]
)
