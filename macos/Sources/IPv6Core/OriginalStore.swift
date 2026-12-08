// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Silva / Blend Tecnologia
import Foundation

/// Guarda o método original de cada serviço em
/// `~/Library/Application Support/IPv6Toggle/original-methods.json`.
public struct OriginalStore: Sendable {
    public let fileURL: URL

    public init(fileURL: URL) { self.fileURL = fileURL }

    public static func defaultStore() -> OriginalStore {
        let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
            ?? URL(fileURLWithPath: NSHomeDirectory()).appendingPathComponent("Library/Application Support")
        return OriginalStore(fileURL: base.appendingPathComponent("IPv6Toggle/original-methods.json"))
    }

    public func load() -> OriginalMethods {
        guard let data = try? Data(contentsOf: fileURL) else { return [:] }
        return decode(data)
    }

    public func save(_ methods: OriginalMethods) throws {
        let dir = fileURL.deletingLastPathComponent()
        try FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        try encode(methods).write(to: fileURL, options: .atomic)
    }
}

public func encode(_ methods: OriginalMethods) throws -> Data {
    let enc = JSONEncoder()
    enc.outputFormatting = [.prettyPrinted, .sortedKeys]
    return try enc.encode(methods.mapValues { $0.rawValue })
}

/// JSON corrompido ou valores desconhecidos são ignorados (nunca derruba o app).
public func decode(_ data: Data) -> OriginalMethods {
    guard let raw = try? JSONDecoder().decode([String: String].self, from: data) else { return [:] }
    var result: OriginalMethods = [:]
    for (k, v) in raw {
        if let m = IPv6Method(rawValue: v), m != .off, m != .manual { result[k] = m }
    }
    return result
}
