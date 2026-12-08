// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
import XCTest
@testable import IPv6Core

final class IconGeometryTests: XCTestCase {
    func testStatesMatchWindowsAndLinux() {
        XCTAssertEqual(IconGeometry.style(.enabled), IconStyle(fill: RGB(46, 158, 79), glyph: .ipv6, slash: false))
        XCTAssertEqual(IconGeometry.style(.disabled), IconStyle(fill: RGB(107, 114, 128), glyph: .ipv6, slash: true))
        XCTAssertEqual(IconGeometry.style(.mixed), IconStyle(fill: RGB(224, 161, 0), glyph: .ipv6, slash: false))
        XCTAssertEqual(IconGeometry.style(.unknown), IconStyle(fill: RGB(156, 163, 175), glyph: .question, slash: false))
        XCTAssertEqual(IconGeometry.slashColor, RGB(220, 38, 38))
    }

    func testContoursInsideSquare() {
        XCTAssertEqual(IconGeometry.contours(.ipv6).count, 6)      // I, P (+furo), v, 6 (+furo)
        XCTAssertEqual(IconGeometry.contours(.question).count, 2)  // gancho e ponto
        for g in [IconGlyph.ipv6, .question] {
            for c in IconGeometry.contours(g) {
                XCTAssertGreaterThanOrEqual(c.count, 3)
                for p in c {
                    XCTAssertTrue((0...IconGeometry.size).contains(p.x) && (0...IconGeometry.size).contains(p.y))
                }
            }
        }
    }

    func testIPOnTopAndV6Below() {
        let tops = IconGeometry.contours(.ipv6).map { $0.map(\.y).min()! }.sorted()
        XCTAssertLessThan(tops.first!, IconGeometry.size / 2)
        XCTAssertGreaterThan(tops.last!, IconGeometry.size / 2)
    }
}
