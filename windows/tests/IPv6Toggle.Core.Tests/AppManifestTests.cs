using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace IPv6Toggle.Core.Tests;

/// <summary>
/// O app.manifest vai embutido no exe; se não for XML válido o Windows nem inicia o processo
/// ("side-by-side configuration is incorrect"). Este teste roda em qualquer SO.
/// </summary>
public class AppManifestTests
{
    private static string ManifestPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IPv6Toggle.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "IPv6Toggle.App", "app.manifest");
    }

    [Fact]
    public void Manifest_is_well_formed_xml_and_ascii()
    {
        var bytes = File.ReadAllBytes(ManifestPath());
        Assert.All(bytes, b => Assert.True(b < 0x80, "app.manifest deve ser só ASCII"));
        var doc = XDocument.Parse(System.Text.Encoding.ASCII.GetString(bytes)); // lança XmlException se inválido
        XNamespace asm1 = "urn:schemas-microsoft-com:asm.v1";
        Assert.Equal(asm1 + "assembly", doc.Root!.Name);
    }

    [Fact]
    public void Manifest_requests_asInvoker()
    {
        var doc = XDocument.Load(ManifestPath());
        var level = doc.Descendants().Single(e => e.Name.LocalName == "requestedExecutionLevel").Attribute("level")!.Value;
        Assert.Equal("asInvoker", level);
    }

    [Fact]
    public void Double_hyphen_in_comment_is_rejected_by_the_parser() =>
        Assert.Throws<XmlException>(() => XDocument.Parse("<a><!-- x --apply y --></a>"));
}
