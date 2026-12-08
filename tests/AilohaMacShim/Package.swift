// swift-tools-version: 5.9
// Test harness only: injects the Ailoha Swift agent into a macOS app with DYLD_INSERT_LIBRARIES.
import PackageDescription

let package = Package(
    name: "AilohaMacShim",
    platforms: [.macOS(.v13)],
    products: [
        .library(name: "AilohaMacShim", type: .dynamic, targets: ["AilohaShimLoader"])
    ],
    dependencies: [
        .package(path: "../../../../../ailoha")
    ],
    targets: [
        .target(name: "AilohaShim", dependencies: [.product(name: "AilohaAgent", package: "ailoha")]),
        .target(name: "AilohaShimLoader", dependencies: ["AilohaShim"])
    ]
)
