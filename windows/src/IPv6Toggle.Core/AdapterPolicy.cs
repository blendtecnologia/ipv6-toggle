// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
namespace IPv6Toggle.Core;

/// <summary>Quais adaptadores o app pode mexer (elegíveis) e quais ele gerencia agora (gerenciados).</summary>
public static class AdapterPolicy
{
    /// <summary>
    /// Elegível = tem a binding ms_tcpip6, não está excluído na config, e é físico ou foi incluído na config.
    /// Esta é a "lista de permissão" que o helper elevado usa para recusar qualquer outro ifIndex
    /// (Hyper-V, WSL, VPN, loopback... ficam de fora por padrão).
    /// </summary>
    public static bool IsEligible(AdapterInfo a, AppConfig cfg)
    {
        if (a.Ipv6Enabled is null) return false;
        if (cfg.IsExcluded(a.Name)) return false;
        return a.Physical || cfg.IsIncluded(a.Name);
    }

    /// <summary>Gerenciado = elegível e conectado (Status "Up").</summary>
    public static bool IsManaged(AdapterInfo a, AppConfig cfg) => IsEligible(a, cfg) && a.IsUp;

    public static IReadOnlyList<AdapterInfo> SelectManaged(IEnumerable<AdapterInfo> all, AppConfig cfg) =>
        all.Where(a => IsManaged(a, cfg)).OrderBy(a => a.IfIndex).ToList();

    public static IReadOnlyList<AdapterInfo> SelectEligible(IEnumerable<AdapterInfo> all, AppConfig cfg) =>
        all.Where(a => IsEligible(a, cfg)).OrderBy(a => a.IfIndex).ToList();
}
