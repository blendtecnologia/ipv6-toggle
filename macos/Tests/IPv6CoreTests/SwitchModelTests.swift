// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
import XCTest
@testable import IPv6Core

final class SwitchModelTests: XCTestCase {
    func testCodeUpdatesNeverProduceAnAction() {
        var m = SwitchModel(overall: .disabled)
        XCTAssertFalse(m.isOn)
        m.sync(to: .enabled)
        XCTAssertTrue(m.isOn)
        XCTAssertFalse(m.busy)
        // o "clique" que só repete a posição atual (ex.: evento atrasado depois de um sync) é ignorado
        XCTAssertNil(m.userToggled(to: true))
    }

    func testUserClickProducesActionAndBlocksSecondClick() {
        var m = SwitchModel(overall: .enabled)
        XCTAssertEqual(m.userToggled(to: false), false)
        XCTAssertTrue(m.busy)
        XCTAssertFalse(m.isOn)
        XCTAssertNil(m.userToggled(to: true))   // outra ação em andamento
        m.sync(to: .enabled)                     // leitura periódica no meio: não mexe
        XCTAssertFalse(m.isOn)
        m.finished(cancelled: false, overall: .disabled)
        XCTAssertFalse(m.busy)
        XCTAssertFalse(m.isOn)
    }

    func testCancelledPasswordRevertsSwitch() {
        var m = SwitchModel(overall: .enabled)
        XCTAssertEqual(m.userToggled(to: false), false)
        m.finished(cancelled: true, overall: .enabled)
        XCTAssertTrue(m.isOn)
        XCTAssertFalse(m.busy)
    }

    func testFailedReadRevertsSwitch() {
        var m = SwitchModel(overall: .disabled)
        XCTAssertEqual(m.userToggled(to: true), true)
        m.finished(cancelled: false, overall: nil)
        XCTAssertFalse(m.isOn)
    }

    func testPartialAndUnknownShowWhatTheClickDoes() {
        var m = SwitchModel(overall: .mixed)
        XCTAssertTrue(m.isOn)                              // parcial: ligado → clicar desliga tudo
        XCTAssertEqual(m.userToggled(to: false), false)
        m = SwitchModel(overall: .unknown)
        XCTAssertFalse(m.isOn)                             // desconhecido: desligado → clicar tenta ligar
        XCTAssertEqual(m.userToggled(to: true), true)
        XCTAssertNotNil(UIText.switchHint(.mixed))
        XCTAssertNotNil(UIText.switchHint(.unknown))
        XCTAssertNil(UIText.switchHint(.enabled))
    }

    func testResultDifferentFromClickFollowsRealState() {
        var m = SwitchModel(overall: .enabled)
        _ = m.userToggled(to: false)
        m.finished(cancelled: false, overall: .mixed)     // só parte desligou
        XCTAssertTrue(m.isOn)
    }
}
