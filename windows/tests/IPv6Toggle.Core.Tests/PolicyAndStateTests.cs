using IPv6Toggle.Core;
using Xunit;

namespace IPv6Toggle.Core.Tests;

public class PolicyAndStateTests
{
    private static readonly AppConfig Cfg = AppConfig.Default;

    [Fact]
    public void Default_policy_manages_only_physical_up_adapters_with_binding()
    {
        var all = AdapterParser.Parse(T.SampleJson);
        var managed = AdapterPolicy.SelectManaged(all, Cfg);
        Assert.Equal(new[] { "Wi-Fi" }, managed.Select(a => a.Name));           // Ethernet está desconectado; vEthernet/Forti são virtuais; sem binding fora
        var eligible = AdapterPolicy.SelectEligible(all, Cfg);
        Assert.Equal(new[] { "Ethernet", "Wi-Fi" }, eligible.Select(a => a.Name)); // ordenado por ifIndex (7, 12)
    }

    [Fact]
    public void Config_can_include_virtual_and_exclude_physical()
    {
        var cfg = AppConfig.Parse("""{"includeAdapters":["fortinet ssl vpn"],"excludeAdapters":["WI-FI"]}""");
        var managed = AdapterPolicy.SelectManaged(AdapterParser.Parse(T.SampleJson), cfg);
        Assert.Equal(new[] { "Fortinet SSL VPN" }, managed.Select(a => a.Name));
    }

    [Theory]
    [InlineData(new[] { true, true }, ToggleState.On)]
    [InlineData(new[] { false, false }, ToggleState.Off)]
    [InlineData(new[] { true, false }, ToggleState.Partial)]
    [InlineData(new[] { true }, ToggleState.On)]
    [InlineData(new[] { false }, ToggleState.Off)]
    public void Evaluate(bool[] v6, ToggleState expected)
    {
        var adapters = v6.Select((b, i) => T.A("n" + i, i + 1, b));
        Assert.Equal(expected, StateEvaluator.Evaluate(adapters));
    }

    [Fact]
    public void Evaluate_without_adapters_or_bindings_is_unknown()
    {
        Assert.Equal(ToggleState.Unknown, StateEvaluator.Evaluate(Array.Empty<AdapterInfo>()));
        Assert.Equal(ToggleState.Unknown, StateEvaluator.Evaluate(new[] { T.A("x", 1, null) }));
    }

    [Fact]
    public void Click_decision()
    {
        Assert.Equal(TargetAction.Off, StateEvaluator.NextAction(ToggleState.On));
        Assert.Equal(TargetAction.On, StateEvaluator.NextAction(ToggleState.Off));
        Assert.Equal(TargetAction.Off, StateEvaluator.NextAction(ToggleState.Partial));
        Assert.Null(StateEvaluator.NextAction(ToggleState.Unknown));
    }

    [Fact]
    public void NeedingChange_only_returns_adapters_that_differ()
    {
        var m = new[] { T.A("a", 1, true), T.A("b", 2, false), T.A("c", 3, true) };
        Assert.Equal(new[] { 1, 3 }, StateEvaluator.NeedingChange(m, TargetAction.Off).Select(a => a.IfIndex));
        Assert.Equal(new[] { 2 }, StateEvaluator.NeedingChange(m, TargetAction.On).Select(a => a.IfIndex));
    }

    [Fact]
    public void Describe_is_in_portuguese() =>
        Assert.Equal("IPv6 desligado", StateEvaluator.Describe(ToggleState.Off));
}

public class ConfigTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Missing_is_default(string? json)
    {
        var c = AppConfig.Parse(json);
        Assert.Empty(c.IncludeAdapters);
        Assert.Null(c.Error);
    }

    [Fact]
    public void Invalid_json_falls_back_to_default_with_error()
    {
        var c = AppConfig.Parse("{oops");
        Assert.NotNull(c.Error);
        Assert.Empty(c.IncludeAdapters);
        Assert.NotNull(AppConfig.Parse("[1,2]").Error);
    }

    [Fact]
    public void Tolerates_comments_trailing_commas_and_bad_entries()
    {
        var c = AppConfig.Parse("""
            { // comentário
              "includeAdapters": ["A", 5, "", "  B  ",],
            }
            """);
        Assert.Equal(new[] { "A", "B" }, c.IncludeAdapters);
    }

    [Fact]
    public void Limits_entries()
    {
        var names = string.Join(",", Enumerable.Range(0, 100).Select(i => $"\"n{i}\""));
        Assert.Equal(AppConfig.MaxEntries, AppConfig.Parse("{\"includeAdapters\":[" + names + "]}").IncludeAdapters.Count);
    }
}
