// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
import Foundation

public enum ToggleOutcome: Equatable, Sendable {
    case nothingToDo
    case applied(target: OverallState, changed: [String])
    case cancelled
}

public enum ControllerError: Error, Equatable, CustomStringConvertible {
    case commandFailed(command: String, status: Int32, stderr: String)
    case noServices

    public var description: String {
        switch self {
        case let .commandFailed(command, status, stderr):
            let msg = stderr.trimmingCharacters(in: .whitespacesAndNewlines)
            return "\(command) falhou (código \(status))" + (msg.isEmpty ? "" : ": \(msg)")
        case .noServices:
            return "nenhum serviço de rede físico habilitado encontrado"
        }
    }
}

/// Orquestra leitura, plano, gravação dos originais e a chamada única de administrador.
/// Não depende de UI: o app e os testes usam o mesmo código.
public final class IPv6Controller: @unchecked Sendable {
    private let runner: CommandRunning
    private let store: OriginalStore
    private let config: IPv6ConfigReading

    public init(runner: CommandRunning = ProcessRunner(), store: OriginalStore = .defaultStore(),
                config: IPv6ConfigReading = defaultConfigReader()) {
        self.runner = runner
        self.store = store
        self.config = config
    }

    public func snapshot() throws -> Snapshot {
        let order = try runner.run(networksetupPath, ["-listnetworkserviceorder"])
        guard order.status == 0 else {
            throw ControllerError.commandFailed(command: "networksetup -listnetworkserviceorder",
                                                status: order.status, stderr: order.stderr)
        }
        var services = parseServiceOrder(order.stdout)
        // Confere com -listallnetworkservices (asterisco = desabilitado); falha aqui não é fatal.
        if let all = try? runner.run(networksetupPath, ["-listallnetworkservices"]), all.status == 0 {
            let disabled = Set(parseAllServices(all.stdout).filter { !$0.enabled }.map { $0.name })
            for i in services.indices where disabled.contains(services[i].name) { services[i].enabled = false }
        }
        var states: [ServiceState] = []
        for s in services {
            if s.isCandidate {
                let info = try runner.run(networksetupPath, ["-getinfo", s.name])
                // getinfo sem a linha "IPv6:" (acontece com Somente link-local): pergunta ao SystemConfiguration.
                let parsed = info.status == 0 ? parseIPv6Method(getInfo: info.stdout) : nil
                states.append(ServiceState(service: s, method: parsed ?? config.configuredMethod(service: s.name)))
            } else {
                states.append(ServiceState(service: s, method: nil))
            }
        }
        return Snapshot(states: states)
    }

    /// Alterna: desligado → religa; qualquer outro estado → desliga.
    public func toggle() throws -> ToggleOutcome {
        let snap = try snapshot()
        return try apply(enable: snap.overall == .disabled, snapshot: snap)
    }

    /// Interruptor do menu: liga (true) ou desliga (false), seja qual for o estado atual.
    public func set(enabled: Bool) throws -> ToggleOutcome {
        try apply(enable: enabled, snapshot: try snapshot())
    }

    private func apply(enable: Bool, snapshot snap: Snapshot) throws -> ToggleOutcome {
        if snap.managed.isEmpty { throw ControllerError.noServices }
        var saved = store.load()
        let plan = enable ? planEnable(snapshot: snap, saved: saved) : planDisable(snapshot: snap, saved: saved)
        let target: OverallState = enable ? .enabled : .disabled

        // Grava os originais ANTES de mexer: se o comando falhar pela metade, nada se perde.
        if !plan.originalsToRecord.isEmpty {
            for (k, v) in plan.originalsToRecord { saved[k] = v }
            try store.save(saved)
        }

        if !plan.changes.isEmpty {
            let script = try adminShellScript(for: plan.changes)
            let result = try runner.run(osascriptPath, osascriptArguments(script: script))
            if result.status != 0 {
                if isUserCancelled(stderr: result.stderr) { return .cancelled }
                throw ControllerError.commandFailed(command: "osascript (administrador)",
                                                    status: result.status, stderr: result.stderr)
            }
        }

        if !plan.originalsToForget.isEmpty {
            for k in plan.originalsToForget { saved[k] = nil }
            try store.save(saved)
        }
        return plan.changes.isEmpty ? .nothingToDo : .applied(target: target, changed: plan.changes.map { $0.service })
    }
}
