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

public class UiTextTests
{
    private static readonly System.Text.RegularExpressions.Regex Tech =
        new(@"\b(ms_tcpip6|binding|ifIndex|Physical|Status|True|False|helper|PowerShell)\b");

    [Fact]
    public void Explanations_match_the_other_platforms()
    {
        Assert.Equal("Ligado: sua conexão usa IPv4 e IPv6", UiText.Explanation(ToggleState.On));
        Assert.Equal("Desligado: só IPv4. Útil com VPN para evitar vazamentos", UiText.Explanation(ToggleState.Off));
        Assert.Equal("Parcial: desligado em algumas redes", UiText.Explanation(ToggleState.Partial));
        foreach (var s in Enum.GetValues<ToggleState>())
        {
            Assert.DoesNotMatch(Tech, UiText.Title(s));
            Assert.DoesNotMatch(Tech, UiText.Explanation(s));
        }
    }

    [Fact]
    public void Switch_and_tooltip()
    {
        Assert.True(UiText.SwitchIsOn(ToggleState.On));
        Assert.True(UiText.SwitchIsOn(ToggleState.Partial));
        Assert.False(UiText.SwitchIsOn(ToggleState.Off));
        Assert.False(UiText.SwitchIsOn(ToggleState.Unknown));
        Assert.Equal("IPv6 Toggle: IPv6 desligado", UiText.Tooltip(ToggleState.Off, false));
        Assert.EndsWith("(erro)", UiText.Tooltip(ToggleState.On, true));
        Assert.True(UiText.Tooltip(ToggleState.Partial, true).Length <= 127);
    }

    [Theory]
    [InlineData("Wi-Fi", "Intel(R) Wi-Fi 6 AX201 160MHz", true, true, false, "Wi-Fi: Desligado")]
    [InlineData("Wi-Fi 2", "Realtek 8821CE Wireless LAN", true, true, true, "Wi-Fi: Ligado")]
    [InlineData("Ethernet", "Realtek PCIe GbE Family Controller", true, false, true, "Cabo de rede: Ligado (desconectado)")]
    [InlineData("Escritório", "Intel(R) Ethernet Connection I219-LM", true, true, false, "Cabo de rede · Escritório: Desligado")]
    [InlineData("Conexão de Rede Bluetooth", "Bluetooth Device (Personal Area Network)", true, true, true, "Bluetooth: Ligado")]
    [InlineData("Fortinet SSL VPN", "Fortinet Virtual Ethernet Adapter (NDIS 6.30)", false, true, true, "VPN · Fortinet SSL VPN: Ligado")]
    public void Network_rows_are_friendly(string name, string desc, bool physical, bool up, bool v6, string expected)
    {
        var a = new AdapterInfo(name, desc, 3, "{g}", up ? "Up" : "Disconnected", physical, v6);
        Assert.Equal(expected, UiText.NetworkRow(a));
        Assert.DoesNotMatch(Tech, UiText.NetworkRow(a));
    }

    [Fact]
    public void Technical_lines_show_raw_values()
    {
        var all = AdapterParser.Parse(T.SampleJson);
        var lines = string.Join("\n", UiText.TechnicalLines(all, AppConfig.Default, ToggleState.On, true, "boom"));
        Assert.Contains("#12 Wi-Fi [Intel(R) Wi-Fi 6 AX201 160MHz]: ms_tcpip6=True Status=Up Physical=True (gerenciado)", lines);
        Assert.Contains("#30 vEthernet (WSL)", lines);
        Assert.Contains("(ignorado)", lines);
        Assert.Contains("#7 Ethernet [Realtek PCIe GbE]: ms_tcpip6=True Status=Disconnected Physical=True (elegível)", lines);
        Assert.Contains("original salvo: sim", lines);
        Assert.Contains("último erro: boom", lines);
    }

    [Fact]
    public void Error_messages()
    {
        Assert.Equal("Não foi possível desligar o IPv6. Tente de novo ou veja os detalhes técnicos.", UiText.ErrorMessage(TargetAction.Off));
        Assert.StartsWith("Não foi possível ligar o IPv6.", UiText.ErrorMessage(TargetAction.On));
        Assert.Contains("(4)", UiText.HelperExitDetail(HelperExitCodes.ValidationFailed));
        Assert.Equal("IPv6 desligado", StateEvaluator.Describe(ToggleState.Off));
    }
}
