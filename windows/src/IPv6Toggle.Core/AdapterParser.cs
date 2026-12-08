// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Text.Json;

namespace IPv6Toggle.Core;

/// <summary>Converte o JSON emitido por <see cref="PowerShellScripts.QueryAdapters"/> em <see cref="AdapterInfo"/>.</summary>
public static class AdapterParser
{
    /// <summary>
    /// Aceita um array JSON ou um objeto único (o ConvertTo-Json do PowerShell 5.1 pode emitir objeto
    /// quando há um só item), BOM no início e saída vazia. Entradas sem nome ou com ifIndex inválido são ignoradas.
    /// </summary>
    /// <exception cref="FormatException">JSON inválido ou de formato inesperado.</exception>
    public static IReadOnlyList<AdapterInfo> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Array.Empty<AdapterInfo>();

        json = json.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new FormatException("Saída do PowerShell não é um JSON válido.", ex);
        }

        using (doc)
        {
            var root = doc.RootElement;
            var result = new List<AdapterInfo>();
            switch (root.ValueKind)
            {
                case JsonValueKind.Array:
                    foreach (var el in root.EnumerateArray())
                        AddIfValid(result, el);
                    break;
                case JsonValueKind.Object:
                    AddIfValid(result, root);
                    break;
                case JsonValueKind.Null:
                    break;
                default:
                    throw new FormatException("Formato inesperado na saída do PowerShell.");
            }
            return result;
        }
    }

    private static void AddIfValid(List<AdapterInfo> list, JsonElement el)
    {
        if (el.ValueKind != JsonValueKind.Object)
            return;

        var name = GetString(el, "Name")?.Trim();
        if (string.IsNullOrEmpty(name))
            return;

        if (!TryGetProp(el, "IfIndex", out var idxEl) || !TryGetInt(idxEl, out var ifIndex) || ifIndex <= 0)
            return;

        bool? ipv6 = null;
        if (TryGetProp(el, "Ipv6Enabled", out var v6El))
        {
            if (v6El.ValueKind == JsonValueKind.True) ipv6 = true;
            else if (v6El.ValueKind == JsonValueKind.False) ipv6 = false;
        }

        var physical = TryGetProp(el, "Physical", out var pEl) && pEl.ValueKind == JsonValueKind.True;

        list.Add(new AdapterInfo(
            name,
            GetString(el, "Description")?.Trim() ?? "",
            ifIndex,
            GetString(el, "Guid")?.Trim() ?? "",
            GetString(el, "Status")?.Trim() ?? "",
            physical,
            ipv6));
    }

    private static bool TryGetProp(JsonElement obj, string name, out JsonElement value)
    {
        foreach (var p in obj.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static string? GetString(JsonElement obj, string name) =>
        TryGetProp(obj, name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static bool TryGetInt(JsonElement el, out int value)
    {
        value = 0;
        if (el.ValueKind == JsonValueKind.Number) return el.TryGetInt32(out value);
        if (el.ValueKind == JsonValueKind.String)
            return int.TryParse(el.GetString(), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out value);
        return false;
    }
}
