// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Xml.Linq;
using Xunit;

namespace IPv6Toggle.Core.Tests;

public class AboutTests
{
    [Fact]
    public void Versao_e_autor_no_fim_dos_detalhes()
    {
        Assert.Equal("Versão: 1.0.0", UiText.VersionLine(new Version(1, 0, 0, 0)));
        Assert.Equal("Versão: ?", UiText.VersionLine(null));
        Assert.Equal("Autor: Blend Tecnologia", UiText.AuthorLine);
        Assert.Equal("https://blendtecnologia.com.br", UiText.AuthorUrl);
    }

    [Fact]
    public void Versao_do_assembly_vem_do_Directory_Build_props()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        var props = XDocument.Load(Path.Combine(dir!.FullName, "Directory.Build.props"));
        var version = props.Descendants("Version").Single().Value;
        Assert.Equal("Versão: " + version, UiText.VersionLine(typeof(UiText).Assembly.GetName().Version));
    }
}
