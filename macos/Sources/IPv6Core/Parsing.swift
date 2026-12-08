// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Silva / Blend Tecnologia
import Foundation

private func lines(_ text: String) -> [String] {
    text.replacingOccurrences(of: "\r\n", with: "\n")
        .split(separator: "\n", omittingEmptySubsequences: false)
        .map(String.init)
}

/// `networksetup -listallnetworkservices`
///
///     An asterisk (*) denotes that a network service is disabled.
///     Wi-Fi
///     *USB 10/100/1000 LAN
///
/// Devolve (nome, habilitado).
public func parseAllServices(_ output: String) -> [(name: String, enabled: Bool)] {
    var result: [(String, Bool)] = []
    for raw in lines(output) {
        let line = raw.trimmingCharacters(in: .whitespaces)
        if line.isEmpty || line.hasPrefix("An asterisk (*)") { continue }
        if line.hasPrefix("*") {
            result.append((String(line.dropFirst()).trimmingCharacters(in: .whitespaces), false))
        } else {
            result.append((line, true))
        }
    }
    return result
}

/// `networksetup -listnetworkserviceorder`
///
///     (1) Wi-Fi
///     (Hardware Port: Wi-Fi, Device: en0)
///
///     (*) Thunderbolt Bridge
///     (Hardware Port: Thunderbolt Bridge, Device: bridge0)
public func parseServiceOrder(_ output: String) -> [NetworkService] {
    var services: [NetworkService] = []
    var pending: (name: String, enabled: Bool)?

    func flush(port: String?, device: String?) {
        if let p = pending {
            services.append(NetworkService(name: p.name, enabled: p.enabled,
                                           hardwarePort: port, device: device))
        }
        pending = nil
    }

    for raw in lines(output) {
        let line = raw.trimmingCharacters(in: .whitespaces)
        if line.isEmpty || line.hasPrefix("An asterisk (*)") { continue }

        if line.hasPrefix("(Hardware Port:"), line.hasSuffix(")") {
            // "(Hardware Port: <porta>, Device: <dev>)" — a porta pode ter vírgulas; o Device é o último campo.
            let inner = String(line.dropFirst(1).dropLast(1))
            var port: String?
            var device: String?
            if let r = inner.range(of: ", Device:", options: .backwards) {
                port = String(inner[inner.index(inner.startIndex, offsetBy: "Hardware Port:".count)..<r.lowerBound])
                    .trimmingCharacters(in: .whitespaces)
                device = String(inner[r.upperBound...]).trimmingCharacters(in: .whitespaces)
                if device?.isEmpty == true { device = nil }
            }
            flush(port: port, device: device)
        } else if line.hasPrefix("("), let close = line.firstIndex(of: ")") {
            flush(port: nil, device: nil) // entrada anterior sem linha de hardware
            let tag = line[line.index(after: line.startIndex)..<close]
            let name = line[line.index(after: close)...].trimmingCharacters(in: .whitespaces)
            if (tag == "*" || Int(tag) != nil), !name.isEmpty {
                pending = (name, tag != "*")
            }
        }
    }
    flush(port: nil, device: nil)
    return services
}

/// Lê a linha `IPv6: ...` de `networksetup -getinfo <serviço>`.
/// "IPv6 IP address", "IPv6 Router" etc. NÃO contam: a chave precisa ser exatamente "IPv6".
public func parseIPv6Method(getInfo output: String) -> IPv6Method? {
    for raw in lines(output) {
        let line = raw.trimmingCharacters(in: .whitespaces)
        guard let colon = line.firstIndex(of: ":") else { continue }
        let key = line[..<colon].trimmingCharacters(in: .whitespaces)
        guard key == "IPv6" else { continue }
        let value = line[line.index(after: colon)...].trimmingCharacters(in: .whitespaces).lowercased()
        switch value {
        case "off": return .off
        case "automatic": return .automatic
        case "manual": return .manual
        default:
            if value.hasPrefix("link") { return .linkLocal }
            return nil
        }
    }
    return nil
}
