// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using IPv6Toggle.Core;

namespace IPv6Toggle.App;

/// <summary>Ícone "IP / v6" desenhado por código a partir de <see cref="IconGeometry"/> (mesmo desenho do Linux e do macOS):
/// verde = ligado, cinza com risco vermelho = desligado, âmbar = parcial, cinza claro com "?" = desconhecido.</summary>
internal static class TrayIcons
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr handle);

    public static Icon Create(ToggleState state, int size)
    {
        size = Math.Max(16, size);
        var style = IconGeometry.Style(state);
        using var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float k = size / IconGeometry.Size; // grade 32×32 → pixels

            using (var path = RoundedRect(new RectangleF(0, 0, size - 1, size - 1), IconGeometry.CornerRadius * k))
            using (var brush = new SolidBrush(Color.FromArgb(style.R, style.G, style.B)))
                g.FillPath(brush, path);

            // texto já em contornos (Noto Sans), preenchido par-ímpar para os furos do "P" e do "6"
            using (var glyphs = new GraphicsPath(FillMode.Alternate))
            {
                foreach (var c in IconGeometry.Contours(style.Glyph))
                {
                    var pts = new PointF[c.Length / 2];
                    for (int i = 0; i < pts.Length; i++)
                        pts[i] = new PointF(c[2 * i] * k, c[2 * i + 1] * k);
                    glyphs.AddPolygon(pts);
                }
                g.FillPath(Brushes.White, glyphs);
            }

            if (style.Slash)
            {
                // risco diagonal vermelho com contorno branco, legível em 16 px
                var (r, gr, b) = IconGeometry.SlashColor;
                using var halo = new Pen(Color.White, IconGeometry.SlashHaloWidth * k) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                using var red = new Pen(Color.FromArgb(r, gr, b), IconGeometry.SlashWidth * k) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                var p1 = new PointF(IconGeometry.SlashX1 * k, IconGeometry.SlashY1 * k);
                var p2 = new PointF(IconGeometry.SlashX2 * k, IconGeometry.SlashY2 * k);
                g.DrawLine(halo, p1, p2);
                g.DrawLine(red, p1, p2);
            }
        }

        var hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone(); // o clone é dono da própria cópia; o HICON original é liberado abaixo
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}
