using IPv6Toggle.Core;
using Xunit;

namespace IPv6Toggle.Core.Tests;

public class HelperArgsTests
{
    [Fact]
    public void Parses_single_group()
    {
        var r = HelperArgs.Parse(new[] { "--apply", "off", "--if", "12,15" });
        Assert.True(r.Ok);
        var g = Assert.Single(r.Request!.Actions);
        Assert.Equal(TargetAction.Off, g.Action);
        Assert.Equal(new[] { 12, 15 }, g.IfIndexes);
    }

    [Fact]
    public void Parses_two_groups_for_restore()
    {
        var r = HelperArgs.Parse(new[] { "--apply", "on", "--if", "1", "--apply", "off", "--if", "2,3" });
        Assert.True(r.Ok);
        Assert.Equal(2, r.Request!.Actions.Count);
    }

    [Theory]
    [InlineData]                                                              // vazio
    [InlineData("--apply", "off")]                                            // falta --if
    [InlineData("--apply", "toggle", "--if", "1")]                            // ação inválida
    [InlineData("--apply", "OFF", "--if", "1")]                               // case-sensitive
    [InlineData("--apply", "off", "--if", "")]
    [InlineData("--apply", "off", "--if", "1,")]
    [InlineData("--apply", "off", "--if", "0")]
    [InlineData("--apply", "off", "--if", "-1")]
    [InlineData("--apply", "off", "--if", "+1")]
    [InlineData("--apply", "off", "--if", "1 ")]
    [InlineData("--apply", "off", "--if", "1;calc")]
    [InlineData("--apply", "off", "--if", "Wi-Fi")]
    [InlineData("--apply", "off", "--if", "1,2'; Remove-Item C:\\ #")]
    [InlineData("--apply", "off", "--if", "١٢")]                              // dígitos árabe-índicos (não ASCII)
    [InlineData("--apply", "off", "--if", "1234567890")]                      // > 9 dígitos
    [InlineData("--apply", "off", "--if", "1,1")]                             // repetido
    [InlineData("--apply", "off", "--if", "1", "--apply", "off", "--if", "2")] // ação repetida
    [InlineData("--apply", "on", "--if", "1", "--apply", "off", "--if", "1")]  // mesmo ifIndex em duas ações
    [InlineData("--if", "1", "--apply", "off")]                               // ordem trocada
    [InlineData("--apply", "off", "--if", "1", "--extra")]
    [InlineData("--apply", "off", "--if", "1", "--apply", "on", "--if", "2", "--apply", "x", "--if", "3")]
    public void Rejects_malformed(params string[] args)
    {
        var r = HelperArgs.Parse(args);
        Assert.False(r.Ok);
        Assert.NotNull(r.Error);
    }

    [Fact]
    public void Rejects_more_than_32_indexes()
    {
        var list = string.Join(",", Enumerable.Range(1, 33));
        Assert.False(HelperArgs.Parse(new[] { "--apply", "off", "--if", list }).Ok);
        var ok = string.Join(",", Enumerable.Range(1, 32));
        Assert.True(HelperArgs.Parse(new[] { "--apply", "off", "--if", ok }).Ok);
    }

    [Fact]
    public void Format_roundtrips()
    {
        var req = new HelperRequest(new[]
        {
            new HelperAction(TargetAction.On, new[] { 4, 9 }),
            new HelperAction(TargetAction.Off, new[] { 12 }),
        });
        var line = HelperArgs.Format(req);
        Assert.Equal("--apply on --if 4,9 --apply off --if 12", line);
        var back = HelperArgs.Parse(line.Split(' '));
        Assert.True(back.Ok);
        Assert.Equal(new[] { 4, 9 }, back.Request!.Actions[0].IfIndexes);
    }

    [Fact]
    public void Format_refuses_invalid_requests()
    {
        Assert.Throws<ArgumentException>(() => HelperArgs.Format(new HelperRequest(Array.Empty<HelperAction>())));
        Assert.Throws<ArgumentException>(() => HelperArgs.Format(new HelperRequest(new[] { new HelperAction(TargetAction.On, new[] { 0 }) })));
        Assert.Throws<ArgumentException>(() => HelperArgs.Format(new HelperRequest(new[] { new HelperAction(TargetAction.On, Array.Empty<int>()) })));
    }

    [Fact]
    public void Detects_helper_invocation()
    {
        Assert.True(HelperArgs.IsHelperInvocation(new[] { "--apply", "off" }));
        Assert.False(HelperArgs.IsHelperInvocation(Array.Empty<string>()));
        Assert.False(HelperArgs.IsHelperInvocation(new[] { "--other" }));
    }
}

public class HelperValidatorTests
{
    private static readonly IReadOnlyList<AdapterInfo> Real = AdapterParser.Parse(T.SampleJson);

    private static HelperRequest Req(TargetAction a, params int[] idx) => new(new[] { new HelperAction(a, idx) });

    [Fact]
    public void Accepts_physical_adapters()
    {
        var v = HelperValidator.Validate(Req(TargetAction.Off, 12, 7), Real, AppConfig.Default);
        Assert.True(v.Ok);
        Assert.Equal(new[] { "Wi-Fi", "Ethernet" }, v.Changes.Select(c => c.Name));
    }

    [Theory]
    [InlineData(30)]   // vEthernet (WSL), virtual
    [InlineData(31)]   // VPN, virtual
    [InlineData(40)]   // sem binding ms_tcpip6
    [InlineData(999)]  // inexistente
    public void Rejects_virtual_missing_or_nonexistent(int idx)
    {
        var v = HelperValidator.Validate(Req(TargetAction.Off, 12, idx), Real, AppConfig.Default);
        Assert.False(v.Ok);
        Assert.Empty(v.Changes);
    }

    [Fact]
    public void Config_include_allows_virtual_and_exclude_blocks_physical()
    {
        var cfg = AppConfig.Parse("""{"includeAdapters":["Fortinet SSL VPN"],"excludeAdapters":["Ethernet"]}""");
        Assert.True(HelperValidator.Validate(Req(TargetAction.Off, 31), Real, cfg).Ok);
        Assert.False(HelperValidator.Validate(Req(TargetAction.Off, 7), Real, cfg).Ok);
    }

    [Fact]
    public void Real_adapters_are_authoritative_even_if_request_lies_about_names()
    {
        // o pedido só tem números; o nome vem sempre da lista real
        var v = HelperValidator.Validate(Req(TargetAction.On, 12), Real, AppConfig.Default);
        Assert.Equal("Wi-Fi", Assert.Single(v.Changes).Name);
    }
}

public class ScriptTests
{
    [Fact]
    public void Apply_script_contains_only_fixed_verbs_and_integers()
    {
        var script = PowerShellScripts.BuildApply(new[]
        {
            new ValidatedChange(12, "Wi-Fi'; Remove-Item C:\\ #", TargetAction.Off), // nome malicioso nunca entra no texto
            new ValidatedChange(7, "Ethernet", TargetAction.Off),
            new ValidatedChange(3, "X", TargetAction.On),
        });
        Assert.DoesNotContain("Remove-Item", script);
        Assert.DoesNotContain("Wi-Fi", script);
        Assert.Contains("Get-NetAdapter -InterfaceIndex 7,12 | Disable-NetAdapterBinding -ComponentID ms_tcpip6 -Confirm:$false", script);
        Assert.Contains("Get-NetAdapter -InterfaceIndex 3 | Enable-NetAdapterBinding -ComponentID ms_tcpip6 -Confirm:$false", script);
        Assert.StartsWith("$ErrorActionPreference = 'Stop'", script);
    }

    [Fact]
    public void Apply_script_rejects_invalid_index() =>
        Assert.Throws<ArgumentException>(() => PowerShellScripts.BuildApply(new[] { new ValidatedChange(0, "x", TargetAction.Off) }));

    [Fact]
    public void Encoded_command_is_utf16le_base64()
    {
        var enc = PowerShellScripts.ToEncodedCommand("Get-Date");
        Assert.Equal("Get-Date", System.Text.Encoding.Unicode.GetString(Convert.FromBase64String(enc)));
    }

    [Fact]
    public void Query_script_never_modifies_anything()
    {
        Assert.DoesNotContain("Enable-", PowerShellScripts.QueryAdapters);
        Assert.DoesNotContain("Disable-", PowerShellScripts.QueryAdapters);
        Assert.DoesNotContain("Set-", PowerShellScripts.QueryAdapters);
        Assert.Contains("ms_tcpip6", PowerShellScripts.QueryAdapters);
    }
}

public class AutostartTests
{
    [Fact]
    public void Quotes_absolute_paths() =>
        Assert.Equal("\"C:\\Users\\Ana Maria\\IPv6Toggle.exe\"", Autostart.BuildCommand(@"C:\Users\Ana Maria\IPv6Toggle.exe"));

    [Theory]
    [InlineData("")]
    [InlineData("IPv6Toggle.exe")]
    [InlineData(@"..\x.exe")]
    [InlineData("C:\\a\".exe")]
    [InlineData("C:\\a\n.exe")]
    public void Rejects_bad_paths(string p) => Assert.Throws<ArgumentException>(() => Autostart.BuildCommand(p));

    [Fact]
    public void PointsTo_ignores_quotes_and_case()
    {
        Assert.True(Autostart.PointsTo("\"C:\\A\\x.exe\"", @"c:\a\X.EXE"));
        Assert.False(Autostart.PointsTo("\"C:\\B\\x.exe\"", @"C:\A\x.exe"));
        Assert.False(Autostart.PointsTo(null, @"C:\A\x.exe"));
    }
}
