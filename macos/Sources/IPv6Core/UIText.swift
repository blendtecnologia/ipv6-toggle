// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
import Foundation

/// Todos os textos da interface, num lugar só (mesmo vocabulário do Linux e do Windows).
/// A vista principal não usa termos técnicos; os valores crus ficam em `technicalLines`.
public enum UIText {
    public static let switchLabel = "IPv6"
    public static let networksTitle = "Suas redes"
    public static let noNetworks = "Nenhuma rede encontrada"
    public static let detailsTitle = "Detalhes técnicos"
    public static let refresh = "Atualizar"
    public static let author = "Blend Tecnologia"
    public static let authorURL = URL(string: "https://blendtecnologia.com.br")!
    /// Fim de "Detalhes técnicos": versão do bundle (CFBundleShortVersionString) e autor; ambos abrem `authorURL`.
    public static func versionLine(_ version: String?) -> String { "Versão: \(version ?? "?")" }
    public static let authorLine = "Autor: \(author)"
    public static let launchAtLogin = "Abrir no login"
    public static let quit = "Sair"
    public static let busy = "Aguarde…"
    public static let on = "Ligado"
    public static let off = "Desligado"
    public static let unknown = "Desconhecido"
    public static let fixedSuffix = " (configuração fixa)"
    public static let localOnlySuffix = " (somente rede local)"
    public static let cancelled = "Nada mudou: a senha de administrador foi cancelada."
    public static let noServices = "Nenhuma rede física (Wi-Fi ou cabo) foi encontrada."

    public static func title(_ s: OverallState) -> String {
        switch s {
        case .enabled: return "IPv6 ligado"
        case .disabled: return "IPv6 desligado"
        case .mixed: return "IPv6 parcial"
        case .unknown: return "IPv6"
        }
    }

    public static func explanation(_ s: OverallState) -> String {
        switch s {
        case .enabled: return "Ligado: sua conexão usa IPv4 e IPv6"
        case .disabled: return "Desligado: só IPv4. Útil com VPN para evitar vazamentos"
        case .mixed: return "Parcial: desligado em algumas redes"
        case .unknown: return "Não foi possível ler o estado. Veja os detalhes técnicos."
        }
    }

    /// Parcial também aparece ligado: ainda há IPv6 ativo, e virar o interruptor desliga tudo.
    public static func switchIsOn(_ s: OverallState) -> Bool { s == .enabled || s == .mixed }

    /// Segunda linha sob o interruptor nos estados em que a posição sozinha não diz o que o clique faz.
    public static func switchHint(_ s: OverallState) -> String? {
        switch s {
        case .mixed: return "Desligue para tirar o IPv6 de todas as redes."
        case .unknown: return "Ligue para tentar ativar o IPv6 em todas as redes."
        case .enabled, .disabled: return nil
        }
    }

    // A barra de menus mostra só o ícone "IP / v6" (IconGeometry.style), sem texto.

    /// Estado amigável de um serviço.
    public static func state(of s: ServiceState) -> String {
        switch s.method {
        case .off: return off
        case .automatic: return on
        case .linkLocal: return off + localOnlySuffix
        case .manual: return on + fixedSuffix
        case nil: return unknown
        }
    }

    /// Linhas de "Suas redes": serviços físicos habilitados (os que o app gerencia e os que ele não altera).
    public static func networkRows(_ snap: Snapshot) -> [String] {
        snap.states.filter { $0.service.isCandidate }.map { "\($0.service.name): \(state(of: $0))" }
    }

    /// Valores crus, só para o submenu "Detalhes técnicos".
    public static func technicalLines(_ snap: Snapshot, overall: OverallState, lastError: String?) -> [String] {
        var lines = ["estado: \(overall) · gerenciados: \(snap.managed.count)"]
        for st in snap.states {
            let dev = st.service.device ?? "-"
            let port = st.service.hardwarePort ?? "?"
            let method = st.method.map { $0 == .linkLocal ? "LinkLocal = somente rede local" : $0.rawValue } ?? "?"
            var flags: [String] = []
            if !st.service.enabled { flags.append("desabilitado") }
            if !st.service.isPhysical { flags.append("não físico") }
            if st.service.isCandidate && !st.isManaged { flags.append("não alterado") }
            let suffix = flags.isEmpty ? "" : " (\(flags.joined(separator: ", ")))"
            lines.append("\(st.service.name) [\(port), \(dev)]: networksetup IPv6=\(method)\(suffix)")
        }
        if let lastError { lines.append("último erro: \(lastError)") }
        return lines
    }

    public static func errorMessage(turningOn: Bool) -> String {
        turningOn
            ? "Não foi possível ligar o IPv6. Tente de novo ou veja os detalhes técnicos."
            : "Não foi possível desligar o IPv6. Tente de novo ou veja os detalhes técnicos."
    }

    public static func accessibilityLabel(_ s: OverallState) -> String { title(s) }
}
