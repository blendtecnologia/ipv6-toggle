// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
namespace IPv6Toggle.Core;

public sealed record ValidatedChange(int IfIndex, string Name, TargetAction Action);

public sealed record ValidationResult(IReadOnlyList<ValidatedChange> Changes, string? Error)
{
    public bool Ok => Error is null;
}

/// <summary>
/// O helper elevado não confia no pedido: relê os adaptadores reais (já com privilégio) e só aceita
/// ifIndex que existam e sejam elegíveis (<see cref="AdapterPolicy.IsEligible"/>).
/// </summary>
public static class HelperValidator
{
    public static ValidationResult Validate(HelperRequest request, IEnumerable<AdapterInfo> realAdapters, AppConfig cfg)
    {
        var byIndex = realAdapters.GroupBy(a => a.IfIndex).ToDictionary(g => g.Key, g => g.First());
        var changes = new List<ValidatedChange>();

        foreach (var group in request.Actions)
        {
            foreach (var idx in group.IfIndexes)
            {
                if (!byIndex.TryGetValue(idx, out var adapter))
                    return Fail($"ifIndex {idx} não corresponde a nenhum adaptador.");
                if (!AdapterPolicy.IsEligible(adapter, cfg))
                    return Fail($"O adaptador '{adapter.Name}' (ifIndex {idx}) não é gerenciável (virtual, excluído ou sem IPv6).");
                changes.Add(new ValidatedChange(idx, adapter.Name, group.Action));
            }
        }
        if (changes.Count == 0)
            return Fail("Nada a fazer.");
        return new ValidationResult(changes, null);
    }

    private static ValidationResult Fail(string e) => new(Array.Empty<ValidatedChange>(), e);
}
