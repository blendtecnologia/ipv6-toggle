// SPDX-License-Identifier: GPL-2.0-or-later
import XCTest
@testable import IPv6Core

/// Runner falso: responde com saídas de exemplo e registra as chamadas.
final class FakeRunner: CommandRunning, @unchecked Sendable {
    var calls: [[String]] = []
    var info: [String: String] = [:]
    var adminResult = CommandResult(status: 0)

    func run(_ executable: String, _ arguments: [String]) throws -> CommandResult {
        calls.append([executable] + arguments)
        if executable == osascriptPath { return adminResult }
        switch arguments.first {
        case "-listnetworkserviceorder": return CommandResult(status: 0, stdout: Fixtures.order)
        case "-listallnetworkservices": return CommandResult(status: 0, stdout: Fixtures.listAll)
        case "-getinfo": return CommandResult(status: 0, stdout: info[arguments[1]] ?? "")
        default: return CommandResult(status: 1, stderr: "?")
        }
    }
}

/// Segunda fonte falsa (no lugar do SystemConfiguration).
struct FakeConfig: IPv6ConfigReading {
    var methods: [String: IPv6Method] = [:]
    func configuredMethod(service: String) -> IPv6Method? { methods[service] }
}

final class ControllerTests: XCTestCase {
    private func tmpStore() -> OriginalStore {
        OriginalStore(fileURL: FileManager.default.temporaryDirectory
            .appendingPathComponent("ipv6toggle-\(UUID().uuidString)/original-methods.json"))
    }

    func testSnapshotOnlyQueriesCandidates() throws {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoAutomatic, "Wi-Fi": Fixtures.infoAutomatic, "Ethernet, Dock": Fixtures.infoManual]
        let snap = try IPv6Controller(runner: r, store: tmpStore(), config: NoConfigReader()).snapshot()
        let getinfoTargets = r.calls.filter { $0.dropFirst().first == "-getinfo" }.map { $0[2] }
        XCTAssertEqual(getinfoTargets, ["USB 10/100/1000 LAN", "Wi-Fi", "Ethernet, Dock"]) // sem VPN nem bridge
        XCTAssertEqual(snap.managed.map { $0.service.name }, ["USB 10/100/1000 LAN", "Wi-Fi"])
        XCTAssertEqual(snap.skipped.map { $0.service.name }, ["Ethernet, Dock"])
        XCTAssertEqual(snap.overall, .enabled)
    }

    func testToggleDisablesWithSingleAdminCallAndSavesOriginals() throws {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoLinkLocal, "Wi-Fi": Fixtures.infoAutomatic, "Ethernet, Dock": Fixtures.infoManual]
        let store = tmpStore()
        let out = try IPv6Controller(runner: r, store: store, config: NoConfigReader()).toggle()
        XCTAssertEqual(out, .applied(target: .disabled, changed: ["Wi-Fi"]))   // LAN em link-local já está desligada
        let admin = r.calls.filter { $0.first == osascriptPath }
        XCTAssertEqual(admin.count, 1)
        let script = admin[0][7]
        XCTAssertTrue(script.contains("-setv6off 'Wi-Fi'"))
        XCTAssertFalse(script.contains("Dock")) // manual intocado
        XCTAssertFalse(script.contains("USB 10/100/1000 LAN"))
        XCTAssertEqual(store.load(), ["Wi-Fi": .automatic])
    }

    func testToggleReenablesRestoringOriginalsAndClearsStore() throws {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoOff, "Wi-Fi": Fixtures.infoOff, "Ethernet, Dock": Fixtures.infoManual]
        let store = tmpStore()
        try store.save(["USB 10/100/1000 LAN": .linkLocal, "Wi-Fi": .automatic])
        let out = try IPv6Controller(runner: r, store: store, config: NoConfigReader()).toggle()
        XCTAssertEqual(out, .applied(target: .enabled, changed: ["USB 10/100/1000 LAN", "Wi-Fi"]))
        let script = r.calls.first { $0.first == osascriptPath }![7]
        XCTAssertTrue(script.contains("-setv6automatic 'USB 10/100/1000 LAN'"))   // nunca volta para link-local
        XCTAssertFalse(script.contains("-setv6LinkLocal"))
        XCTAssertTrue(script.contains("-setv6automatic 'Wi-Fi'"))
        XCTAssertTrue(store.load().isEmpty)
    }

    func testSetEnabledFromMixedTurnsEverythingOn() throws {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoOff, "Wi-Fi": Fixtures.infoAutomatic, "Ethernet, Dock": Fixtures.infoManual]
        let out = try IPv6Controller(runner: r, store: tmpStore(), config: NoConfigReader()).set(enabled: true)
        XCTAssertEqual(out, .applied(target: .enabled, changed: ["USB 10/100/1000 LAN"]))
        let script = r.calls.first { $0.first == osascriptPath }![7]
        XCTAssertTrue(script.contains("-setv6automatic 'USB 10/100/1000 LAN'"))
        XCTAssertFalse(script.contains("'Wi-Fi'"))
    }

    func testSetDisabledWhenAlreadyOffDoesNothing() throws {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoOff, "Wi-Fi": Fixtures.infoOff, "Ethernet, Dock": Fixtures.infoManual]
        XCTAssertEqual(try IPv6Controller(runner: r, store: tmpStore(), config: NoConfigReader()).set(enabled: false), .nothingToDo)
        XCTAssertTrue(r.calls.filter { $0.first == osascriptPath }.isEmpty)
    }

    func testCancelledKeepsStoreRecordButReportsCancelled() throws {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoAutomatic, "Wi-Fi": Fixtures.infoAutomatic, "Ethernet, Dock": Fixtures.infoManual]
        r.adminResult = CommandResult(status: 1, stderr: "execution error: User canceled. (-128)")
        XCTAssertEqual(try IPv6Controller(runner: r, store: tmpStore(), config: NoConfigReader()).toggle(), .cancelled)
    }

    func testAdminFailureThrows() {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoAutomatic, "Wi-Fi": Fixtures.infoAutomatic, "Ethernet, Dock": Fixtures.infoManual]
        r.adminResult = CommandResult(status: 1, stderr: "boom")
        XCTAssertThrowsError(try IPv6Controller(runner: r, store: tmpStore(), config: NoConfigReader()).toggle())
    }

    func testNoServicesThrows() {
        let r = FakeRunner() // todos sem info → método desconhecido
        XCTAssertThrowsError(try IPv6Controller(runner: r, store: tmpStore(), config: NoConfigReader()).toggle()) {
            XCTAssertEqual($0 as? ControllerError, .noServices)
        }
    }

    func testStoreRoundTripAndCorruption() throws {
        let store = tmpStore()
        try store.save(["Wi-Fi": .automatic, "LAN": .linkLocal])
        XCTAssertEqual(store.load(), ["Wi-Fi": .automatic, "LAN": .linkLocal])
        XCTAssertEqual(decode(Data("não é json".utf8)), [:])
        XCTAssertEqual(decode(Data(#"{"Wi-Fi":"off","LAN":"bogus","X":"automatic"}"#.utf8)), ["X": .automatic])
    }

    // Mac real (macOS 27): Wi-Fi em "Somente link-local" não traz a linha "IPv6:" no getinfo.
    func testWiFiWithoutIPv6LineFallsBackToSystemConfiguration() throws {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoAutomatic, "Wi-Fi": Fixtures.infoNoIPv6Line, "Ethernet, Dock": Fixtures.infoManual]
        let store = tmpStore()
        let c = IPv6Controller(runner: r, store: store, config: FakeConfig(methods: ["Wi-Fi": .linkLocal]))
        let snap = try c.snapshot()
        XCTAssertEqual(snap.managed.map { $0.service.name }, ["USB 10/100/1000 LAN", "Wi-Fi"])
        XCTAssertEqual(snap.overall, .mixed)   // LAN automática + Wi-Fi só rede local
        // ligar: Wi-Fi em link-local vai para automatic
        XCTAssertEqual(try c.set(enabled: true), .applied(target: .enabled, changed: ["Wi-Fi"]))
        let script = r.calls.first { $0.first == osascriptPath }![7]
        XCTAssertTrue(script.contains("-setv6automatic 'Wi-Fi'"))
    }

    func testGetInfoLineWinsOverSystemConfiguration() throws {
        let r = FakeRunner()
        r.info = ["USB 10/100/1000 LAN": Fixtures.infoOff, "Wi-Fi": Fixtures.infoOff, "Ethernet, Dock": Fixtures.infoManual]
        let c = IPv6Controller(runner: r, store: tmpStore(), config: FakeConfig(methods: ["Wi-Fi": .automatic]))
        XCTAssertEqual(try c.snapshot().overall, .disabled)
    }

    func testConfigMethodMapping() {
        XCTAssertEqual(ipv6Method(configMethod: "Automatic", protocolEnabled: true), .automatic)
        XCTAssertEqual(ipv6Method(configMethod: "LinkLocal", protocolEnabled: true), .linkLocal)
        XCTAssertEqual(ipv6Method(configMethod: "Manual", protocolEnabled: true), .manual)
        XCTAssertEqual(ipv6Method(configMethod: "RouterAdvertisement", protocolEnabled: true), .manual)
        XCTAssertEqual(ipv6Method(configMethod: "Automatic", protocolEnabled: false), .off)
        XCTAssertNil(ipv6Method(configMethod: nil, protocolEnabled: true))
    }

    /// Só leitura, no Mac de verdade: IPV6TOGGLE_LIVE=1 swift test --filter testLiveSnapshot
    func testLiveSnapshot() throws {
        guard ProcessInfo.processInfo.environment["IPV6TOGGLE_LIVE"] == "1" else { throw XCTSkip("defina IPV6TOGGLE_LIVE=1") }
        let snap = try IPv6Controller(store: tmpStore()).snapshot()
        for st in snap.states {
            print("LIVE \(st.service.name) [\(st.service.device ?? "-")] candidato=\(st.service.isCandidate) método=\(st.method.map { $0.rawValue } ?? "nil") gerenciado=\(st.isManaged)")
        }
        print("LIVE overall=\(snap.overall)")
    }
}
