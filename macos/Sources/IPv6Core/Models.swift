// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
import Foundation

/// Método de IPv6 de um serviço de rede, como o `networksetup` o descreve.
public enum IPv6Method: String, Codable, Equatable, Sendable {
    case off
    case automatic
    case linkLocal
    case manual

    /// Argumento do `networksetup` que aplica este método (nil para `.manual`: nunca aplicamos).
    public var networksetupFlag: String? {
        switch self {
        case .off: return "-setv6off"
        case .automatic: return "-setv6automatic"
        case .linkLocal: return "-setv6LinkLocal"
        case .manual: return nil
        }
    }

    public var displayName: String {
        switch self {
        case .off: return "desligado"
        case .automatic: return "automático"
        case .linkLocal: return "somente rede local"
        case .manual: return "manual"
        }
    }
}

/// Um serviço listado por `networksetup -listnetworkserviceorder`.
public struct NetworkService: Equatable, Sendable {
    public var name: String
    public var enabled: Bool
    public var hardwarePort: String?
    public var device: String?

    public init(name: String, enabled: Bool, hardwarePort: String? = nil, device: String? = nil) {
        self.name = name
        self.enabled = enabled
        self.hardwarePort = hardwarePort
        self.device = device
    }

    /// Serviço físico (Wi-Fi, Ethernet, adaptador USB/Thunderbolt): dispositivo `enN`.
    /// VPNs (sem dispositivo, ppp*, utun*), bridges e afins ficam de fora.
    public var isPhysical: Bool {
        guard let device, device.hasPrefix("en") else { return false }
        let digits = device.dropFirst(2)
        return !digits.isEmpty && digits.allSatisfy { $0.isNumber }
    }

    /// Entra no toggle: habilitado e físico.
    public var isCandidate: Bool { enabled && isPhysical }
}

public struct ServiceState: Equatable, Sendable {
    public var service: NetworkService
    /// nil quando a saída do `getinfo` não trouxe uma linha "IPv6:" reconhecível.
    public var method: IPv6Method?

    public init(service: NetworkService, method: IPv6Method?) {
        self.service = service
        self.method = method
    }

    /// Gerenciável: candidato com método conhecido e diferente de manual.
    public var isManaged: Bool {
        guard service.isCandidate, let method else { return false }
        return method != .manual
    }
}

public enum OverallState: Equatable, Sendable {
    case enabled, disabled, mixed, unknown
}

public struct Snapshot: Equatable, Sendable {
    public var states: [ServiceState]
    public var managed: [ServiceState] { states.filter { $0.isManaged } }
    /// Candidatos que não vamos tocar (manual ou método desconhecido).
    public var skipped: [ServiceState] { states.filter { $0.service.isCandidate && !$0.isManaged } }

    public init(states: [ServiceState]) { self.states = states }

    public var overall: OverallState { summarize(managed.compactMap { $0.method }) }
}

/// Sem IPv6 de internet: desligado ou "Somente link-local" (só endereços fe80, que não saem da rede local).
public func hasNoInternetIPv6(_ m: IPv6Method) -> Bool { m == .off || m == .linkLocal }

/// Resume uma lista de métodos: todos sem IPv6 de internet (off/linkLocal) → disabled; todos automatic → enabled;
/// misturado → mixed; vazia → unknown.
public func summarize(_ methods: [IPv6Method]) -> OverallState {
    if methods.isEmpty { return .unknown }
    if methods.allSatisfy(hasNoInternetIPv6) { return .disabled }
    if methods.allSatisfy({ $0 == .automatic }) { return .enabled }
    return .mixed
}
