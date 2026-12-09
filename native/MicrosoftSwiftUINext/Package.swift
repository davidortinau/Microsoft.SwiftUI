// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "MicrosoftSwiftUINext",
    platforms: [.iOS("18.0"), .macOS("15.0")],
    products: [
        .library(name: "MicrosoftSwiftUINext", type: .dynamic, targets: ["MicrosoftSwiftUINext"])
    ],
    targets: [
        .target(name: "MicrosoftSwiftUINext"),
        .testTarget(name: "MicrosoftSwiftUINextTests", dependencies: ["MicrosoftSwiftUINext"])
    ]
)
