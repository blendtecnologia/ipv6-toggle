// SPDX-License-Identifier: GPL-2.0-or-later
import XCTest
@testable import IPv6Core

final class UITextTests: XCTestCase {
    private let technical = ["method", "disabled", "automatic", "networksetup", "sysctl", "hybrid", "Off", "Automatic"]

    func testExplanationsMatchOtherPlatforms() {
        XCTAssertEqual(UIText.explanation(.enabled), "Ligado: sua conexão usa IPv4 e IPv6")
        XCTAssertEqual(UIText.explanation(.disabled), "Desligado: só IPv4. Útil com VPN para evitar vazamentos")
        XCTAssertEqual(UIText.explanation(.mixed), "Parcial: desligado em algumas redes")
        for s in [OverallState.enabled, .disabled, .mixed, .unknown] {
            for t in technical {
                XCTAssertFalse(UIText.title(s).contains(t))
                XCTAssertFalse(UIText.explanation(s).contains(t))
            }
        }
    }

    func testSwitchAndBar() {
        XCTAssertTrue(UIText.switchIsOn(.enabled))
        XCTAssertTrue(UIText.switchIsOn(.mixed))
        XCTAssertFalse(UIText.switchIsOn(.disabled))
        XCTAssertFalse(UIText.switchIsOn(.unknown))
        // barra: só o ícone; risco vermelho só no desligado, "?" só no desconhecido
        XCTAssertTrue(IconGeometry.style(.disabled).slash)
        XCTAssertFalse(IconGeometry.style(.enabled).slash)
        XCTAssertEqual(IconGeometry.style(.unknown).glyph, .question)
    }

    func testNetworkRowsAreFriendly() {
        let wifi = NetworkService(name: "Wi-Fi", enabled: true, hardwarePort: "Wi-Fi", device: "en0")
        let eth = NetworkService(name: "USB 10/100/1000 LAN", enabled: true, hardwarePort: "USB 10/100/1000 LAN", device: "en7")
        let fixed = NetworkService(name: "Escritório", enabled: true, hardwarePort: "Ethernet", device: "en1")
        let vpn = NetworkService(name: "FortiClient", enabled: true, hardwarePort: nil, device: nil)
        let snap = Snapshot(states: [
            ServiceState(service: wifi, method: .off),
            ServiceState(service: eth, method: .automatic),
            ServiceState(service: fixed, method: .manual),
            ServiceState(service: vpn, method: nil),
        ])
        XCTAssertEqual(UIText.networkRows(snap), [
            "Wi-Fi: Desligado",
            "USB 10/100/1000 LAN: Ligado",
            "Escritório: Ligado (configuração fixa)",
        ])
        let tech = UIText.technicalLines(snap, overall: snap.overall, lastError: "boom").joined(separator: "\n")
        XCTAssertTrue(tech.contains("Wi-Fi [Wi-Fi, en0]: networksetup IPv6=off"))
        XCTAssertTrue(tech.contains("FortiClient [?, -]: networksetup IPv6=? (não físico)"))
        XCTAssertTrue(tech.contains("Escritório [Ethernet, en1]: networksetup IPv6=manual (não alterado)"))
        XCTAssertTrue(tech.contains("último erro: boom"))
    }

    func testErrorMessages() {
        XCTAssertEqual(UIText.errorMessage(turningOn: false),
                       "Não foi possível desligar o IPv6. Tente de novo ou veja os detalhes técnicos.")
        XCTAssertTrue(UIText.errorMessage(turningOn: true).hasPrefix("Não foi possível ligar o IPv6."))
    }

    func testAboutLines() {
        XCTAssertEqual(UIText.versionLine("1.0.0"), "Versão: 1.0.0")
        XCTAssertEqual(UIText.versionLine(nil), "Versão: ?")
        XCTAssertEqual(UIText.authorLine, "Autor: Blend Tecnologia")
        XCTAssertEqual(UIText.authorURL.absoluteString, "https://blendtecnologia.com.br")
    }

    func testLinkLocalShowsAsOffInPlainPortuguese() {
        let wifi = NetworkService(name: "Wi-Fi", enabled: true, hardwarePort: "Wi-Fi", device: "en0")
        let snap = Snapshot(states: [ServiceState(service: wifi, method: .linkLocal)])
        XCTAssertEqual(UIText.networkRows(snap), ["Wi-Fi: Desligado (somente rede local)"])
        XCTAssertEqual(snap.overall, .disabled)
        XCTAssertTrue(UIText.technicalLines(snap, overall: snap.overall, lastError: nil)[1].contains("somente rede local"))
    }
}
