// swift-tools-version: 5.9
// Test harness only: injects the Ailoha Swift agent into a macOS app with DYLD_INSERT_LIBRARIES.
import PackageDescription
import Foundation

// AILOHA_SRC selects the Ailoha checkout (for example a worktree with a fix); default ~/work/ailoha.
let ailohaPath = ProcessInfo.processInfo.environment["AILOHA_SRC"] ?? "../../../../../ailoha"
let ailohaIdentity = URL(fileURLWithPath: ailohaPath).lastPathComponent.lowercased()

let package = Package(
    name: "AilohaMacShim",
    platforms: [.macOS(.v13)],
    products: [
        .library(name: "AilohaMacShim", type: .dynamic, targets: ["AilohaShimLoader"])
    ],
    dependencies: [
        .package(path: ailohaPath)
    ],
    targets: [
        .target(name: "AilohaShim", dependencies: [.product(name: "AilohaAgent", package: ailohaIdentity)]),
        .target(name: "AilohaShimLoader", dependencies: ["AilohaShim"])
    ]
)
