// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Silva / Blend Tecnologia
namespace IPv6Toggle.Core;

/// <summary>Valor gravado em HKCU\Software\Microsoft\Windows\CurrentVersion\Run.</summary>
public static class Autostart
{
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ValueName = "IPv6Toggle";

    /// <summary>Caminho entre aspas. Recusa caminhos vazios, relativos ou com aspas/caracteres de controle.</summary>
    public static string BuildCommand(string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath)) throw new ArgumentException("Caminho vazio.", nameof(exePath));
        if (exePath.Any(c => c == '"' || char.IsControl(c))) throw new ArgumentException("Caminho inválido.", nameof(exePath));
        bool rooted = exePath.Length >= 3 && char.IsAsciiLetter(exePath[0]) && exePath[1] == ':' && (exePath[2] == '\\' || exePath[2] == '/');
        bool unc = exePath.StartsWith(@"\\", StringComparison.Ordinal);
        if (!rooted && !unc) throw new ArgumentException("O caminho deve ser absoluto.", nameof(exePath));
        return "\"" + exePath + "\"";
    }

    /// <summary>Verdadeiro se o valor do Run aponta para o exe atual (ignorando aspas e maiúsculas).</summary>
    public static bool PointsTo(string? runValue, string exePath) =>
        !string.IsNullOrWhiteSpace(runValue) &&
        string.Equals(runValue.Trim().Trim('"'), exePath, StringComparison.OrdinalIgnoreCase);
}
