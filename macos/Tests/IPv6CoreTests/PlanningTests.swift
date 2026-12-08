// SPDX-License-Identifier: GPL-2.0-or-later
import XCTest
@testable import IPv6Core

private func svc(_ name: String, _ device: String?, enabled: Bool = true, _ m: IPv6Method?) -> ServiceState {
    ServiceState(service: NetworkService(name: name, enabled: enabled, device: device), method: m)
}

final class PlanningTests: XCTestCase {
    func testDisablePlansOnlyManagedAndRecordsOriginals() {
        let snap = Snapshot(states: [
            svc("Wi-Fi", "en0", .automatic),
            svc("LAN", "en5", .linkLocal),
            svc("Fixo", "en6", .manual),            // manual: intocado
            svc("VPN", nil, .automatic),            // VPN: ignorada
            svc("Bridge", "bridge0", enabled: false, .automatic),
            svc("Já off", "en7", .off),
        ])
        let p = planDisable(snapshot: snap, saved: [:])
        XCTAssertEqual(p.changes.map { $0.service }, ["Wi-Fi"])   // link-local já conta como desligado
        XCTAssertTrue(p.changes.allSatisfy { $0.target == .off })
        XCTAssertEqual(p.originalsToRecord, ["Wi-Fi": .automatic])
    }

    func testDisableDoesNotOverwriteSavedOriginal() {
        let snap = Snapshot(states: [svc("Wi-Fi", "en0", .automatic)])
        let p = planDisable(snapshot: snap, saved: ["Wi-Fi": .linkLocal])
        XCTAssertEqual(p.changes.count, 1)
        XCTAssertTrue(p.originalsToRecord.isEmpty)
    }

    func testEnableAlwaysGoesToAutomaticNeverLinkLocal() {
        let snap = Snapshot(states: [
            svc("Wi-Fi", "en0", .off), svc("LAN", "en5", .off), svc("Novo", "en6", .off), svc("Local", "en8", .linkLocal),
        ])
        let p = planEnable(snapshot: snap, saved: ["Wi-Fi": .automatic, "LAN": .linkLocal])
        XCTAssertEqual(p.changes, [
            PlannedChange(service: "Wi-Fi", from: .off, target: .automatic),
            PlannedChange(service: "LAN", from: .off, target: .automatic),
            PlannedChange(service: "Novo", from: .off, target: .automatic),
            PlannedChange(service: "Local", from: .linkLocal, target: .automatic),
        ])
        XCTAssertEqual(Set(p.originalsToForget), ["Wi-Fi", "LAN"])
    }

    func testEnableForgetsStaleRecordAndSkipsManual() {
        let snap = Snapshot(states: [svc("Wi-Fi", "en0", .automatic), svc("Fixo", "en6", .manual)])
        let p = planEnable(snapshot: snap, saved: ["Wi-Fi": .automatic, "Fixo": .automatic])
        XCTAssertTrue(p.changes.isEmpty)
        XCTAssertEqual(p.originalsToForget, ["Wi-Fi"])
    }

    func testSnapshotOverallIgnoresManualAndVPN() {
        let snap = Snapshot(states: [svc("Wi-Fi", "en0", .off), svc("Fixo", "en6", .manual), svc("VPN", nil, .automatic)])
        XCTAssertEqual(snap.overall, .disabled)
        XCTAssertEqual(snap.skipped.map { $0.service.name }, ["Fixo"])
    }
}
