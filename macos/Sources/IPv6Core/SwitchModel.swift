// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
import Foundation

/// Estado do interruptor "IPv6" do menu, sem UI (testável no Linux).
///
/// Regras:
/// * `sync(to:)` é a única forma de o CÓDIGO mudar a posição e nunca devolve ação: atualizar o menu
///   não liga nem desliga nada (o "toggle fantasma" que tivemos no GNOME 50).
/// * Só `userToggled(to:)` (clique do usuário) devolve uma ação, e só se não houver outra em andamento.
/// * Ao terminar, a posição segue o estado lido de novo; se a senha foi cancelada (ou a leitura falhou),
///   volta para onde estava antes do clique.
/// * Parcial aparece ligado (clicar desliga tudo); desconhecido aparece desligado (clicar tenta ligar).
public struct SwitchModel: Equatable, Sendable {
    public private(set) var isOn: Bool
    public private(set) var busy = false
    private var beforeClick: Bool

    public init(overall: OverallState = .unknown) {
        isOn = UIText.switchIsOn(overall)
        beforeClick = isOn
    }

    /// Atualização vinda do código (leitura periódica, menu abrindo). Ignorada durante uma ação.
    public mutating func sync(to overall: OverallState) {
        guard !busy else { return }
        isOn = UIText.switchIsOn(overall)
    }

    /// O usuário virou o interruptor. Devolve `true` (ligar) / `false` (desligar), ou nil se deve ser ignorado.
    public mutating func userToggled(to on: Bool) -> Bool? {
        guard !busy, on != isOn else { return nil }
        beforeClick = isOn
        isOn = on
        busy = true
        return on
    }

    /// A ação terminou. `overall` = estado relido (nil se a leitura falhou).
    public mutating func finished(cancelled: Bool, overall: OverallState?) {
        busy = false
        if cancelled || overall == nil {
            isOn = beforeClick
        } else if let overall {
            isOn = UIText.switchIsOn(overall)
        }
    }
}
