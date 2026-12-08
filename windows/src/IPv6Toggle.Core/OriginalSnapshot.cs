// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
namespace IPv6Toggle.Core;

public sealed record SnapshotEntry(string Guid, string Name, bool Ipv6Enabled);

/// <summary>Estado original do IPv6 por adaptador, salvo antes do primeiro "desligar" para poder restaurar.</summary>
public sealed record OriginalSnapshot(DateTime CapturedAtUtc, IReadOnlyList<SnapshotEntry> Entries)
{
    public static OriginalSnapshot From(IEnumerable<AdapterInfo> adapters, DateTime nowUtc) =>
        new(nowUtc,
            adapters.Where(a => a.Ipv6Enabled.HasValue)
                    .Select(a => new SnapshotEntry(a.Guid, a.Name, a.Ipv6Enabled!.Value))
                    .ToList());
}

public sealed record RestorePlan(IReadOnlyList<AdapterInfo> ToEnable, IReadOnlyList<AdapterInfo> ToDisable)
{
    public bool IsEmpty => ToEnable.Count == 0 && ToDisable.Count == 0;

    /// <summary>
    /// Compara o snapshot com os adaptadores elegíveis atuais (por GUID; sem GUID, pelo nome) e devolve só o
    /// que realmente difere. Adaptadores que sumiram, ou que deixaram de ser elegíveis, são ignorados.
    /// </summary>
    public static RestorePlan Build(OriginalSnapshot snapshot, IEnumerable<AdapterInfo> eligibleNow)
    {
        var enable = new List<AdapterInfo>();
        var disable = new List<AdapterInfo>();
        foreach (var a in eligibleNow)
        {
            var entry = snapshot.Entries.FirstOrDefault(e => Matches(e, a));
            if (entry is null || a.Ipv6Enabled is null || a.Ipv6Enabled.Value == entry.Ipv6Enabled)
                continue;
            (entry.Ipv6Enabled ? enable : disable).Add(a);
        }
        return new RestorePlan(enable, disable);
    }

    private static bool Matches(SnapshotEntry e, AdapterInfo a)
    {
        if (!string.IsNullOrEmpty(e.Guid) && !string.IsNullOrEmpty(a.Guid))
            return string.Equals(e.Guid, a.Guid, StringComparison.OrdinalIgnoreCase);
        return string.Equals(e.Name, a.Name, StringComparison.OrdinalIgnoreCase);
    }
}
