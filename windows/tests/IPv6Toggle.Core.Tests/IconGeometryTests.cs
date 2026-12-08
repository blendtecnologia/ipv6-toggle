// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using IPv6Toggle.Core;
using Xunit;

namespace IPv6Toggle.Core.Tests;

public class IconGeometryTests
{
    [Fact]
    public void Estados_tem_cores_desenho_e_risco_certos()
    {
        Assert.Equal(new IconStyle(46, 158, 79, IconGlyph.IPv6, false), IconGeometry.Style(ToggleState.On));
        Assert.Equal(new IconStyle(107, 114, 128, IconGlyph.IPv6, true), IconGeometry.Style(ToggleState.Off));
        Assert.Equal(new IconStyle(224, 161, 0, IconGlyph.IPv6, false), IconGeometry.Style(ToggleState.Partial));
        Assert.Equal(new IconStyle(156, 163, 175, IconGlyph.Question, false), IconGeometry.Style(ToggleState.Unknown));
    }

    [Theory]
    [InlineData(IconGlyph.IPv6, 6)]      // I, P (+furo), v, 6 (+furo)
    [InlineData(IconGlyph.Question, 2)]  // gancho e ponto
    public void Contornos_validos_e_dentro_do_quadrado(IconGlyph glyph, int contornos)
    {
        var cs = IconGeometry.Contours(glyph);
        Assert.Equal(contornos, cs.Length);
        foreach (var c in cs)
        {
            Assert.True(c.Length >= 6 && c.Length % 2 == 0);
            Assert.All(c, v => Assert.InRange(v, 0f, IconGeometry.Size));
        }
    }

    [Fact]
    public void IP_fica_em_cima_e_v6_embaixo()
    {
        var cs = IconGeometry.Contours(IconGlyph.IPv6);
        float MinY(float[] c) => Enumerable.Range(0, c.Length / 2).Min(i => c[2 * i + 1]);
        var tops = cs.Select(MinY).OrderBy(y => y).ToArray();
        Assert.True(tops[0] < IconGeometry.Size / 2 && tops[^1] > IconGeometry.Size / 2);
    }
}
