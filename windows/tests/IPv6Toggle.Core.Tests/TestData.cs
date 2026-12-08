using IPv6Toggle.Core;

namespace IPv6Toggle.Core.Tests;

internal static class T
{
    public static AdapterInfo A(string name, int idx, bool? v6, bool up = true, bool physical = true, string? guid = null) =>
        new(name, name + " desc", idx, guid ?? $"{{GUID-{idx}}}", up ? "Up" : "Disconnected", physical, v6);

    // JSON como o Windows PowerShell 5.1 emite (ConvertTo-Json -Compress)
    public const string SampleJson =
        """
        [{"Name":"Wi-Fi","Description":"Intel(R) Wi-Fi 6 AX201 160MHz","IfIndex":12,"Guid":"{AAAA-1}","Status":"Up","Physical":true,"Ipv6Enabled":true},
         {"Name":"Ethernet","Description":"Realtek PCIe GbE","IfIndex":7,"Guid":"{AAAA-2}","Status":"Disconnected","Physical":true,"Ipv6Enabled":true},
         {"Name":"vEthernet (WSL)","Description":"Hyper-V Virtual Ethernet Adapter","IfIndex":30,"Guid":"{AAAA-3}","Status":"Up","Physical":false,"Ipv6Enabled":true},
         {"Name":"Fortinet SSL VPN","Description":"Fortinet Virtual Ethernet Adapter","IfIndex":31,"Guid":"{AAAA-4}","Status":"Up","Physical":false,"Ipv6Enabled":false},
         {"Name":"Sem binding","Description":"x","IfIndex":40,"Guid":"{AAAA-5}","Status":"Up","Physical":true,"Ipv6Enabled":null}]
        """;
}
