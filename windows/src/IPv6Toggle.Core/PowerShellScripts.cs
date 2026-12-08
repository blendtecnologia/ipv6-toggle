// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Silva / Blend Tecnologia
using System.Globalization;
using System.Text;

namespace IPv6Toggle.Core;

public static class PowerShellScripts
{
    /// <summary>
    /// Lista todos os adaptadores com a binding ms_tcpip6 e a marca de "físico", em JSON compacto.
    /// Leitura apenas: funciona sem administrador. Todos os campos são convertidos para string/int/bool
    /// explicitamente (no PowerShell 5.1 enums viram números no ConvertTo-Json).
    /// </summary>
    public const string QueryAdapters = """
        $ErrorActionPreference = 'Stop'
        [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
        $phys = @(Get-NetAdapter -Physical -ErrorAction SilentlyContinue | ForEach-Object { [int]$_.ifIndex })
        $bind = @{}
        Get-NetAdapterBinding -ComponentID ms_tcpip6 -ErrorAction SilentlyContinue | ForEach-Object { $bind[[string]$_.Name] = [bool]$_.Enabled }
        $out = @(Get-NetAdapter -ErrorAction SilentlyContinue | ForEach-Object {
          $n = [string]$_.Name
          [pscustomobject]@{
            Name        = $n
            Description = [string]$_.InterfaceDescription
            IfIndex     = [int]$_.ifIndex
            Guid        = [string]$_.InterfaceGuid
            Status      = [string]$_.Status
            Physical    = [bool]($phys -contains [int]$_.ifIndex)
            Ipv6Enabled = $(if ($bind.ContainsKey($n)) { $bind[$n] } else { $null })
          }
        })
        ConvertTo-Json -InputObject $out -Compress -Depth 3
        """;

    /// <summary>
    /// Script de aplicação. É montado SOMENTE com verbos fixos e inteiros já validados:
    /// nenhum nome de adaptador entra no texto do comando.
    /// </summary>
    public static string BuildApply(IEnumerable<ValidatedChange> changes)
    {
        var sb = new StringBuilder();
        sb.AppendLine("$ErrorActionPreference = 'Stop'");
        foreach (var group in changes.GroupBy(c => c.Action))
        {
            var indexes = group.Select(c => c.IfIndex).Distinct().OrderBy(i => i).ToList();
            if (indexes.Count == 0 || indexes.Any(i => i <= 0))
                throw new ArgumentException("ifIndex inválido.", nameof(changes));
            var verb = group.Key == TargetAction.On ? "Enable-NetAdapterBinding" : "Disable-NetAdapterBinding";
            sb.Append("Get-NetAdapter -InterfaceIndex ")
              .Append(string.Join(",", indexes.Select(i => i.ToString(CultureInfo.InvariantCulture))))
              .Append(" | ").Append(verb).AppendLine(" -ComponentID ms_tcpip6 -Confirm:$false");
        }
        return sb.ToString();
    }

    /// <summary>Codifica para <c>powershell.exe -EncodedCommand</c> (Base64 de UTF-16LE).</summary>
    public static string ToEncodedCommand(string script) =>
        Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
}
