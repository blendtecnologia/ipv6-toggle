// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
import Foundation
#if canImport(SystemConfiguration)
import SystemConfiguration
#endif

/// Segunda fonte, sem privilégios, para o método de IPv6 configurado num serviço.
///
/// Num Mac real (macOS 27), `networksetup -getinfo "Wi-Fi"` com IPv6 em **Somente link-local** não imprime a
/// linha `IPv6: ...` (só `IPv6 IP address`/`IPv6 Router`). Sem esta segunda fonte o Wi-Fi ficava "desconhecido",
/// fora dos serviços gerenciados, e desligar o IPv6 não mexia justamente na conexão em uso.
public protocol IPv6ConfigReading: Sendable {
    /// Método configurado para o serviço com este nome; nil se não souber.
    func configuredMethod(service: String) -> IPv6Method?
}

/// Sem segunda fonte (Linux/CI e testes).
public struct NoConfigReader: IPv6ConfigReading {
    public init() {}
    public func configuredMethod(service: String) -> IPv6Method? { nil }
}

/// Converte a configuração IPv6 do SystemConfiguration (`ConfigMethod`) no nosso método.
/// Protocolo desabilitado = desligado. Métodos que não aplicamos (Manual, RouterAdvertisement, 6to4) = manual,
/// para nunca serem alterados.
public func ipv6Method(configMethod: String?, protocolEnabled: Bool) -> IPv6Method? {
    guard protocolEnabled else { return .off }
    switch configMethod {
    case "Automatic": return .automatic
    case "LinkLocal": return .linkLocal
    case "Manual", "RouterAdvertisement", "6to4": return .manual
    default: return nil
    }
}

#if canImport(SystemConfiguration)
/// Lê o conjunto de rede atual (mesma configuração que o `networksetup` altera), só leitura.
public struct SystemConfigurationReader: IPv6ConfigReading {
    public init() {}

    public func configuredMethod(service: String) -> IPv6Method? {
        guard let prefs = SCPreferencesCreate(nil, "IPv6Toggle" as CFString, nil),
              let set = SCNetworkSetCopyCurrent(prefs),
              let services = SCNetworkSetCopyServices(set) as? [SCNetworkService] else { return nil }
        for s in services where (SCNetworkServiceGetName(s) as String?) == service {
            guard let proto = SCNetworkServiceCopyProtocol(s, kSCNetworkProtocolTypeIPv6) else { return nil }
            let conf = SCNetworkProtocolGetConfiguration(proto) as? [String: Any]
            return ipv6Method(configMethod: conf?[kSCPropNetIPv6ConfigMethod as String] as? String,
                              protocolEnabled: SCNetworkProtocolGetEnabled(proto))
        }
        return nil
    }
}
#endif

/// No macOS, o SystemConfiguration; nos outros sistemas, nada.
public func defaultConfigReader() -> IPv6ConfigReading {
    #if canImport(SystemConfiguration)
    return SystemConfigurationReader()
    #else
    return NoConfigReader()
    #endif
}
