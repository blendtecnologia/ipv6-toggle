// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Text.RegularExpressions;

namespace IPv6Toggle.Core;

/// <summary>
/// Todos os textos da interface, num lugar só (mesmo vocabulário do Linux e do macOS).
/// A vista principal não usa termos técnicos; os valores crus ficam em <see cref="TechnicalLines"/>.
/// </summary>
public static class UiText
{
    public const string AppName = "IPv6 Toggle";
    public const string SwitchLabel = "IPv6";
    public const string NetworksTitle = "Suas redes";
    public const string NoNetworks = "Nenhuma rede encontrada";
    public const string DetailsTitle = "Detalhes técnicos";
    public const string OpenLog = "Abrir log";
    public const string OpenConfigFolder = "Abrir pasta de configuração";
    public const string Refresh = "Atualizar";
    public const string Author = "Blend Tecnologia";
    public const string AuthorUrl = "https://blendtecnologia.com.br";
    public const string AuthorLine = "Autor: " + Author;
    public const string SiteOpenFailed = "Não foi possível abrir o site.";

    /// <summary>Fim de "Detalhes técnicos": versão do assembly (1.0.0, sem a revisão); clicar abre <see cref="AuthorUrl"/>.</summary>
    public static string VersionLine(Version? v) => "Versão: " + (v is null ? "?" : v.ToString(3));
    public const string Restore = "Restaurar estado original";
    public const string Autostart = "Iniciar com o Windows";
    public const string Quit = "Sair";
    public const string Busy = "Aguarde…";
    public const string On = "Ligado";
    public const string Off = "Desligado";
    public const string Disconnected = "desconectado";
    public const string Cancelled = "Nada mudou: a permissão de administrador foi negada.";
    public const string NoAdapters = "Nenhuma rede física (Wi-Fi ou cabo) conectada foi encontrada.";
    public const string LogMissing = "Ainda não há log. Ele é criado na primeira vez que o IPv6 é ligado ou desligado.";
    public const string AlreadyOriginal = "As redes já estão como estavam antes.";
    public const string NoSnapshot = "Não há estado original salvo.";
    public const string Restored = "Estado original restaurado.";
    public const string RestoreFailed = "Não foi possível restaurar o estado original. Tente de novo ou veja os detalhes técnicos.";
    public const string ReadFailed = "Não foi possível ler as suas redes. Veja os detalhes técnicos.";
    public const string AutostartOn = "O IPv6 Toggle vai iniciar com o Windows.";
    public const string AutostartOff = "O IPv6 Toggle não inicia mais com o Windows.";
    public const string AutostartFailed = "Não foi possível mudar a opção \"Iniciar com o Windows\".";
    public const string ConfigInvalid = "O arquivo de configuração tem um erro e foi ignorado. Veja os detalhes técnicos.";

    public static string Title(ToggleState s) => s switch
    {
        ToggleState.On => "IPv6 ligado",
        ToggleState.Off => "IPv6 desligado",
        ToggleState.Partial => "IPv6 parcial",
        _ => "IPv6",
    };

    public static string Explanation(ToggleState s) => s switch
    {
        ToggleState.On => "Ligado: sua conexão usa IPv4 e IPv6",
        ToggleState.Off => "Desligado: só IPv4. Útil com VPN para evitar vazamentos",
        ToggleState.Partial => "Parcial: desligado em algumas redes",
        _ => "Nenhuma rede ativa encontrada, ou não foi possível ler o estado.",
    };

    /// <summary>Parcial também aparece ligado: ainda há IPv6 ativo, e clicar desliga tudo.</summary>
    public static bool SwitchIsOn(ToggleState s) => s is ToggleState.On or ToggleState.Partial;

    /// <summary>Tooltip do ícone (o Windows limita a 127 caracteres).</summary>
    public static string Tooltip(ToggleState s, bool hasError)
    {
        var t = AppName + ": " + Title(s) + (hasError ? " (erro)" : "");
        return t.Length > 127 ? t[..127] : t;
    }

    private static readonly Regex GenericName = new(
        @"^(wi-?fi|ethernet|conex[aã]o local|local area connection|rede|network|(conex[aã]o de rede )?bluetooth|bluetooth network connection)( \d+)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Tipo amigável a partir da descrição do driver.</summary>
    public static string Kind(AdapterInfo a)
    {
        var d = a.Description + " " + a.Name;
        if (Regex.IsMatch(d, "bluetooth", RegexOptions.IgnoreCase)) return "Bluetooth";
        if (Regex.IsMatch(d, @"\b(wi-?fi|wireless|wlan|802\.11)", RegexOptions.IgnoreCase)) return "Wi-Fi";
        if (Regex.IsMatch(d, @"\b(mobile broadband|wwan|lte|5g|celular)\b", RegexOptions.IgnoreCase)) return "Rede celular";
        if (!a.Physical) return Regex.IsMatch(d, @"\b(vpn|fortinet|tap|tun|wireguard)", RegexOptions.IgnoreCase) ? "VPN" : "Rede virtual";
        return "Cabo de rede";
    }

    /// <summary>Linha de "Suas redes", ex.: "Wi-Fi · Escritório: Desligado".</summary>
    public static string NetworkRow(AdapterInfo a)
    {
        var kind = Kind(a);
        var label = GenericName.IsMatch(a.Name.Trim()) ? kind : $"{kind} · {a.Name.Trim()}";
        var state = a.Ipv6Enabled switch { true => On, false => Off, _ => "Desconhecido" };
        if (!a.IsUp) state += " (" + Disconnected + ")";
        return $"{label}: {state}";
    }

    /// <summary>Valores crus, só para o submenu "Detalhes técnicos".</summary>
    public static IReadOnlyList<string> TechnicalLines(
        IEnumerable<AdapterInfo> all, AppConfig cfg, ToggleState state, bool hasSnapshot, string? lastError)
    {
        var lines = new List<string> { $"estado: {state} · original salvo: {(hasSnapshot ? "sim" : "não")}" };
        foreach (var a in all.OrderBy(x => x.IfIndex))
        {
            var tag = AdapterPolicy.IsManaged(a, cfg) ? "gerenciado" : AdapterPolicy.IsEligible(a, cfg) ? "elegível" : "ignorado";
            var v6 = a.Ipv6Enabled is null ? "?" : a.Ipv6Enabled.Value ? "True" : "False";
            lines.Add($"#{a.IfIndex} {a.Name} [{a.Description}]: ms_tcpip6={v6} Status={a.Status} Physical={a.Physical} ({tag})");
        }
        if (cfg.IncludeAdapters.Count > 0) lines.Add("config includeAdapters: " + string.Join(", ", cfg.IncludeAdapters));
        if (cfg.ExcludeAdapters.Count > 0) lines.Add("config excludeAdapters: " + string.Join(", ", cfg.ExcludeAdapters));
        if (cfg.Error is not null) lines.Add("config: " + cfg.Error);
        if (lastError is not null) lines.Add("último erro: " + lastError);
        return lines;
    }

    public static string ErrorMessage(TargetAction target) => target == TargetAction.On
        ? "Não foi possível ligar o IPv6. Tente de novo ou veja os detalhes técnicos."
        : "Não foi possível desligar o IPv6. Tente de novo ou veja os detalhes técnicos.";

    /// <summary>Descrição técnica de um código de saída do helper (vai para "último erro").</summary>
    public static string HelperExitDetail(int code) => code switch
    {
        HelperExitCodes.BadArguments => "helper: argumentos recusados (2)",
        HelperExitCodes.NotAdmin => "helper: sem privilégio de administrador (3)",
        HelperExitCodes.ValidationFailed => "helper: adaptadores mudaram ou não são gerenciáveis (4)",
        HelperExitCodes.PowerShellFailed => "helper: o PowerShell recusou a alteração (5), veja helper.log",
        HelperExitCodes.QueryFailed => "helper: não leu os adaptadores (6)",
        _ => $"helper: código {code}",
    };
}
