// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Silva / Blend Tecnologia
using System.Text.Json;

namespace IPv6Toggle.Core;

/// <summary>
/// Configuração opcional em %LOCALAPPDATA%\IPv6Toggle\config.json.
/// Por padrão só adaptadores físicos ativos são gerenciados; aqui o usuário pode incluir um adaptador
/// virtual (VPN, por exemplo) ou excluir um físico, sempre pelo nome do adaptador.
/// </summary>
public sealed class AppConfig
{
    public const int MaxEntries = 32;
    public const int MaxNameLength = 256;

    public IReadOnlyList<string> IncludeAdapters { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ExcludeAdapters { get; init; } = Array.Empty<string>();

    /// <summary>Mensagem se o arquivo existia mas estava inválido (a configuração padrão é usada).</summary>
    public string? Error { get; init; }

    public static AppConfig Default { get; } = new();

    public bool IsIncluded(string name) => Contains(IncludeAdapters, name);
    public bool IsExcluded(string name) => Contains(ExcludeAdapters, name);

    private static bool Contains(IReadOnlyList<string> list, string name) =>
        list.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Lê o JSON de forma tolerante: qualquer problema devolve a configuração padrão com <see cref="Error"/>.</summary>
    public static AppConfig Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Default;
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
            });
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return new AppConfig { Error = "config.json deve ser um objeto JSON." };

            return new AppConfig
            {
                IncludeAdapters = ReadNames(doc.RootElement, "includeAdapters"),
                ExcludeAdapters = ReadNames(doc.RootElement, "excludeAdapters"),
            };
        }
        catch (JsonException ex)
        {
            return new AppConfig { Error = "config.json inválido: " + ex.Message };
        }
    }

    private static List<string> ReadNames(JsonElement root, string prop)
    {
        var result = new List<string>();
        foreach (var p in root.EnumerateObject())
        {
            if (!string.Equals(p.Name, prop, StringComparison.OrdinalIgnoreCase) ||
                p.Value.ValueKind != JsonValueKind.Array)
                continue;
            foreach (var el in p.Value.EnumerateArray())
            {
                if (el.ValueKind != JsonValueKind.String) continue;
                var s = el.GetString()?.Trim();
                if (string.IsNullOrEmpty(s) || s.Length > MaxNameLength) continue;
                result.Add(s);
                if (result.Count >= MaxEntries) return result;
            }
        }
        return result;
    }
}
