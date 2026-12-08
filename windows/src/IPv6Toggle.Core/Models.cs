// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
namespace IPv6Toggle.Core;

/// <summary>Um adaptador de rede como lido do Windows (Get-NetAdapter + Get-NetAdapterBinding).</summary>
/// <param name="Name">Nome do adaptador (ex.: "Wi-Fi", "Ethernet").</param>
/// <param name="Description">InterfaceDescription (ex.: "Intel(R) Wi-Fi 6 AX201").</param>
/// <param name="IfIndex">ifIndex numérico. É o identificador usado para aplicar a mudança.</param>
/// <param name="Guid">InterfaceGuid, identidade estável entre reinícios.</param>
/// <param name="Status">Status textual do Windows ("Up", "Disconnected", "Disabled"...).</param>
/// <param name="Physical">true se Get-NetAdapter -Physical lista o adaptador (hardware real).</param>
/// <param name="Ipv6Enabled">Binding ms_tcpip6: true/false, ou null se o adaptador não tem a binding.</param>
public sealed record AdapterInfo(
    string Name,
    string Description,
    int IfIndex,
    string Guid,
    string Status,
    bool Physical,
    bool? Ipv6Enabled)
{
    public bool IsUp => string.Equals(Status, "Up", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Estado agregado do IPv6 nos adaptadores gerenciados.</summary>
public enum ToggleState
{
    /// <summary>Nenhum adaptador gerenciado (sem rede ativa ou leitura falhou).</summary>
    Unknown,
    /// <summary>IPv6 ligado em todos.</summary>
    On,
    /// <summary>IPv6 desligado em todos.</summary>
    Off,
    /// <summary>Misto: ligado em alguns e desligado em outros.</summary>
    Partial,
}

public enum TargetAction
{
    On,
    Off,
}
