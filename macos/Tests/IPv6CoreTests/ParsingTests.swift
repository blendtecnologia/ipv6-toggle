// SPDX-License-Identifier: GPL-2.0-or-later
import XCTest
@testable import IPv6Core

final class ParsingTests: XCTestCase {
    func testParseAllServices() {
        let r = parseAllServices(Fixtures.listAll)
        XCTAssertEqual(r.map { $0.name }, ["Wi-Fi", "USB 10/100/1000 LAN", "Thunderbolt Bridge", "Fortinet VPN"])
        XCTAssertEqual(r.map { $0.enabled }, [true, true, false, true])
    }

    func testParseServiceOrder() {
        let r = parseServiceOrder(Fixtures.order)
        XCTAssertEqual(r.map { $0.name }, ["USB 10/100/1000 LAN", "Wi-Fi", "Fortinet VPN", "Thunderbolt Bridge", "Ethernet, Dock"])
        XCTAssertEqual(r.map { $0.device }, ["en5", "en0", nil, "bridge0", "en7"])
        XCTAssertEqual(r.map { $0.enabled }, [true, true, true, false, true])
        XCTAssertEqual(r[4].hardwarePort, "Ethernet, Dock") // porta com vírgula
    }

    func testCandidatesIgnoreVPNBridgeAndDisabled() {
        let c = parseServiceOrder(Fixtures.order).filter { $0.isCandidate }.map { $0.name }
        XCTAssertEqual(c, ["USB 10/100/1000 LAN", "Wi-Fi", "Ethernet, Dock"])
    }

    func testIsPhysical() {
        XCTAssertTrue(NetworkService(name: "a", enabled: true, device: "en0").isPhysical)
        XCTAssertTrue(NetworkService(name: "a", enabled: true, device: "en12").isPhysical)
        XCTAssertFalse(NetworkService(name: "a", enabled: true, device: "ppp0").isPhysical)
        XCTAssertFalse(NetworkService(name: "a", enabled: true, device: "utun3").isPhysical)
        XCTAssertFalse(NetworkService(name: "a", enabled: true, device: "enx").isPhysical)
        XCTAssertFalse(NetworkService(name: "a", enabled: true, device: nil).isPhysical)
    }

    func testParseIPv6Method() {
        XCTAssertEqual(parseIPv6Method(getInfo: Fixtures.infoAutomatic), .automatic)
        XCTAssertEqual(parseIPv6Method(getInfo: Fixtures.infoOff), .off)
        XCTAssertEqual(parseIPv6Method(getInfo: Fixtures.infoManual), .manual)
        XCTAssertEqual(parseIPv6Method(getInfo: Fixtures.infoLinkLocal), .linkLocal)
        XCTAssertNil(parseIPv6Method(getInfo: Fixtures.infoNoIPv6Line))
        XCTAssertNil(parseIPv6Method(getInfo: ""))
    }

    func testCRLFAndBlankInput() {
        XCTAssertEqual(parseServiceOrder("(1) Wi-Fi\r\n(Hardware Port: Wi-Fi, Device: en0)\r\n").count, 1)
        XCTAssertTrue(parseServiceOrder("").isEmpty)
        XCTAssertTrue(parseAllServices("").isEmpty)
    }

    func testSummarize() {
        XCTAssertEqual(summarize([]), .unknown)
        XCTAssertEqual(summarize([.off, .off]), .disabled)
        XCTAssertEqual(summarize([.automatic, .linkLocal]), .mixed)
        XCTAssertEqual(summarize([.linkLocal]), .disabled)   // só rede local = sem IPv6 de internet
        XCTAssertEqual(summarize([.off, .linkLocal]), .disabled)
        XCTAssertEqual(summarize([.off, .automatic]), .mixed)
    }
}
