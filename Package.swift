// swift-tools-version: 6.0
import PackageDescription

let package = Package(
    name: "AIBreak",
    platforms: [.macOS(.v14)],
    products: [.executable(name: "AIBreak", targets: ["AIBreak"])],
    targets: [
        .target(name: "BreakCore"),
        .executableTarget(name: "AIBreak", dependencies: ["BreakCore"]),
        .executableTarget(name: "ClockChecks", dependencies: ["BreakCore"], path: "Tests/BreakCoreTests")
    ]
)
