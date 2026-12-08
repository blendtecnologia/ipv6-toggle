// swift-tools-version:5.9
// SPDX-License-Identifier: GPL-2.0-or-later
import PackageDescription

let package = Package(
    name: "IPv6Toggle",
    platforms: [.macOS(.v13)],
    products: [
        .executable(name: "IPv6Toggle", targets: ["IPv6Toggle"]),
        .library(name: "IPv6Core", targets: ["IPv6Core"]),
    ],
    targets: [
        // Lógica pura (parse, planejamento, escape, estado salvo). Só Foundation:
        // compila e testa também no Linux.
        .target(name: "IPv6Core"),
        // App de barra de menus (SwiftUI/AppKit). No Linux compila só um stub.
        .executableTarget(name: "IPv6Toggle", dependencies: ["IPv6Core"]),
        .testTarget(name: "IPv6CoreTests", dependencies: ["IPv6Core"]),
    ]
)
