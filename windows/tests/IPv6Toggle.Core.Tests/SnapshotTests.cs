using IPv6Toggle.Core;
using Xunit;

namespace IPv6Toggle.Core.Tests;

public class SnapshotTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "ipv6toggle-tests-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Fact]
    public void Store_roundtrips_snapshot_and_deletes()
    {
        var store = new StateStore(Path.Combine(_dir, "sub"));
        Assert.Null(store.LoadSnapshot());
        Assert.False(store.HasSnapshot());

        var snap = OriginalSnapshot.From(new[] { T.A("Wi-Fi", 12, true), T.A("Ethernet", 7, false), T.A("nobind", 1, null) },
            new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal(2, snap.Entries.Count);
        store.SaveSnapshot(snap);

        var back = store.LoadSnapshot();
        Assert.NotNull(back);
        Assert.Equal(snap.CapturedAtUtc, back!.CapturedAtUtc);
        Assert.Equal(new[] { ("Wi-Fi", true), ("Ethernet", false) }, back.Entries.Select(e => (e.Name, e.Ipv6Enabled)));
        Assert.False(File.Exists(store.SnapshotPath + ".tmp"));

        store.DeleteSnapshot();
        Assert.Null(store.LoadSnapshot());
    }

    [Fact]
    public void Corrupt_snapshot_is_treated_as_missing()
    {
        Directory.CreateDirectory(_dir);
        var store = new StateStore(_dir);
        File.WriteAllText(store.SnapshotPath, "{ não é json");
        Assert.Null(store.LoadSnapshot());
        File.WriteAllText(store.SnapshotPath, "{\"Entries\":null}");
        Assert.Null(store.LoadSnapshot());
    }

    [Fact]
    public void Config_is_read_from_disk()
    {
        Directory.CreateDirectory(_dir);
        var store = new StateStore(_dir);
        Assert.Null(store.LoadConfig().Error);
        File.WriteAllText(store.ConfigPath, """{"includeAdapters":["VPN"]}""");
        Assert.Equal(new[] { "VPN" }, store.LoadConfig().IncludeAdapters);
    }

    [Fact]
    public void Restore_plan_only_changes_what_differs_and_ignores_unknown_adapters()
    {
        var snap = new OriginalSnapshot(DateTime.UtcNow, new[]
        {
            new SnapshotEntry("{G-12}", "Wi-Fi", true),
            new SnapshotEntry("{G-7}", "Ethernet", false),
            new SnapshotEntry("{G-99}", "Sumiu", true),
            new SnapshotEntry("{G-5}", "Igual", true),
        });
        var now = new[]
        {
            T.A("Wi-Fi renomeado", 12, false, guid: "{g-12}"), // casa por GUID (case-insensitive) mesmo renomeado
            T.A("Ethernet", 7, true, guid: "{G-7}"),
            T.A("Igual", 5, true, guid: "{G-5}"),
            T.A("Novo", 8, false, guid: "{G-8}"),               // não estava no snapshot: intocado
        };
        var plan = RestorePlan.Build(snap, now);
        Assert.Equal(new[] { 12 }, plan.ToEnable.Select(a => a.IfIndex));
        Assert.Equal(new[] { 7 }, plan.ToDisable.Select(a => a.IfIndex));
        Assert.False(plan.IsEmpty);
    }

    [Fact]
    public void Restore_plan_falls_back_to_name_without_guid_and_can_be_empty()
    {
        var snap = new OriginalSnapshot(DateTime.UtcNow, new[] { new SnapshotEntry("", "Wi-Fi", true) });
        var a = new AdapterInfo("wi-fi", "", 3, "", "Up", true, true);
        Assert.True(RestorePlan.Build(snap, new[] { a }).IsEmpty);
        Assert.Equal(new[] { 3 }, RestorePlan.Build(snap, new[] { a with { Ipv6Enabled = false } }).ToEnable.Select(x => x.IfIndex));
    }
}
