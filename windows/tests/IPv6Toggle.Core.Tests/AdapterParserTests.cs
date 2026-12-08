using IPv6Toggle.Core;
using Xunit;

namespace IPv6Toggle.Core.Tests;

public class AdapterParserTests
{
    [Fact]
    public void Parses_array()
    {
        var list = AdapterParser.Parse(T.SampleJson);
        Assert.Equal(5, list.Count);
        var wifi = list[0];
        Assert.Equal("Wi-Fi", wifi.Name);
        Assert.Equal(12, wifi.IfIndex);
        Assert.True(wifi.Physical);
        Assert.True(wifi.IsUp);
        Assert.True(wifi.Ipv6Enabled);
        Assert.False(list[3].Ipv6Enabled);
        Assert.Null(list[4].Ipv6Enabled);
        Assert.False(list[1].IsUp);
    }

    [Fact]
    public void Parses_single_object_as_emitted_by_powershell_for_one_item()
    {
        var list = AdapterParser.Parse("""{"Name":"Wi-Fi","IfIndex":3,"Status":"Up","Physical":true,"Ipv6Enabled":false}""");
        var a = Assert.Single(list);
        Assert.Equal(3, a.IfIndex);
        Assert.False(a.Ipv6Enabled);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \r\n")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Empty_inputs_give_empty_list(string? json) => Assert.Empty(AdapterParser.Parse(json));

    [Fact]
    public void Tolerates_bom_and_property_case()
    {
        var list = AdapterParser.Parse("\uFEFF" + """[{"name":"Wi-Fi","ifindex":"5","status":"up","physical":true,"ipv6enabled":true}]""");
        var a = Assert.Single(list);
        Assert.Equal(5, a.IfIndex);
        Assert.True(a.IsUp);
    }

    [Fact]
    public void Skips_entries_without_name_or_valid_ifindex()
    {
        var list = AdapterParser.Parse("""
            [{"Name":"","IfIndex":1},{"Name":"A","IfIndex":0},{"Name":"B","IfIndex":-3},{"Name":"C"},{"Name":"D","IfIndex":4},42,"x"]
            """);
        Assert.Equal("D", Assert.Single(list).Name);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("\"string\"")]
    [InlineData("42")]
    public void Invalid_throws_FormatException(string json) =>
        Assert.Throws<FormatException>(() => AdapterParser.Parse(json));

    [Fact]
    public void Unicode_names_survive()
    {
        var list = AdapterParser.Parse("""[{"Name":"Conexão Wi‑Fi 2","IfIndex":9,"Status":"Up","Physical":true,"Ipv6Enabled":true}]""");
        Assert.Equal("Conexão Wi‑Fi 2", list[0].Name);
    }
}
