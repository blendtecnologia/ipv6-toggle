// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
import Foundation

/// Uma mudança a aplicar com o `networksetup`.
public struct PlannedChange: Equatable, Sendable {
    public var service: String
    public var from: IPv6Method
    public var target: IPv6Method
}

/// Originais salvos: nome do serviço → método antes de desligarmos.
public typealias OriginalMethods = [String: IPv6Method]

public struct Plan: Equatable, Sendable {
    public var changes: [PlannedChange]
    /// Originais a gravar ANTES de aplicar (desligar).
    public var originalsToRecord: OriginalMethods
    /// Registros a apagar depois de aplicar (religar), ou obsoletos.
    public var originalsToForget: [String]
}

/// Desligar: todo serviço gerenciado com IPv6 de internet (automatic) vai para off; guarda o método original
/// (sem sobrescrever um original já guardado). "Somente link-local" já conta como desligado e fica como está.
public func planDisable(snapshot: Snapshot, saved: OriginalMethods) -> Plan {
    var changes: [PlannedChange] = []
    var record: OriginalMethods = [:]
    for s in snapshot.managed {
        guard let method = s.method, !hasNoInternetIPv6(method) else { continue }
        changes.append(PlannedChange(service: s.service.name, from: method, target: .off))
        if saved[s.service.name] == nil { record[s.service.name] = method }
    }
    return Plan(changes: changes, originalsToRecord: record, originalsToForget: [])
}

/// Religar: todo serviço gerenciado sem IPv6 de internet (off ou "Somente link-local") vai para automatic.
/// Ligar significa ter IPv6 de verdade: nunca restauramos link-local. Os registros guardados são descartados
/// e nunca tocamos em manual.
public func planEnable(snapshot: Snapshot, saved: OriginalMethods) -> Plan {
    var changes: [PlannedChange] = []
    var forget: [String] = []
    for s in snapshot.managed {
        let name = s.service.name
        if let method = s.method, hasNoInternetIPv6(method) {
            changes.append(PlannedChange(service: name, from: method, target: .automatic))
            if saved[name] != nil { forget.append(name) }
        } else if saved[name] != nil {
            forget.append(name)
        }
    }
    return Plan(changes: changes, originalsToRecord: [:], originalsToForget: forget)
}

// MARK: - Escape e comando de administrador

public enum CommandBuildError: Error, Equatable {
    case invalidServiceName(String)
    case unsupportedTarget(IPv6Method)
}

/// Aspas simples POSIX: `a'b` → `'a'\''b'`. Seguro para qualquer texto sem NUL.
public func shellQuote(_ s: String) -> String {
    "'" + s.replacingOccurrences(of: "'", with: "'\\''") + "'"
}

/// Nome de serviço aceitável: não vazio, ≤ 255 caracteres, sem caracteres de controle
/// (incluindo quebras de linha e NUL). Qualquer outro texto é escapado por `shellQuote`.
public func isValidServiceName(_ name: String) -> Bool {
    if name.isEmpty || name.count > 255 { return false }
    return !name.unicodeScalars.contains { CharacterSet.controlCharacters.contains($0) }
}

public let networksetupPath = "/usr/sbin/networksetup"
public let osascriptPath = "/usr/bin/osascript"

/// Script `sh` com TODAS as mudanças, para uma única autenticação. Cada serviço é uma chamada
/// de `networksetup` com caminho absoluto e nome entre aspas simples; tenta todos e sai com
/// status 1 se algum falhar.
public func adminShellScript(for changes: [PlannedChange]) throws -> String {
    var parts = ["x=0"]
    for c in changes {
        guard isValidServiceName(c.service) else { throw CommandBuildError.invalidServiceName(c.service) }
        guard let flag = c.target.networksetupFlag else { throw CommandBuildError.unsupportedTarget(c.target) }
        parts.append("\(networksetupPath) \(flag) \(shellQuote(c.service)) || x=1")
    }
    parts.append("exit $x")
    return parts.joined(separator: "; ")
}

/// Argumentos do `osascript` que executam `script` com privilégios de administrador.
///
/// O script do shell NÃO é interpolado no código AppleScript: vai como argumento (`argv`) do
/// processo — o AppleScript é uma constante. O app executa o osascript direto (sem shell
/// intermediário), então o único parse de shell é o do próprio `do shell script`, coberto por `shellQuote`.
public func osascriptArguments(script: String, prompt: String = "O IPv6 Toggle precisa de permissão de administrador para alterar o IPv6 dos serviços de rede.") -> [String] {
    [
        "-e", "on run argv",
        "-e", "do shell script (item 1 of argv) with prompt (item 2 of argv) with administrator privileges",
        "-e", "end run",
        script,
        prompt,
    ]
}

/// osascript cancelado pelo usuário: "User canceled. (-128)".
public func isUserCancelled(stderr: String) -> Bool {
    stderr.contains("-128") || stderr.lowercased().contains("user canceled") || stderr.lowercased().contains("user cancelled")
}
