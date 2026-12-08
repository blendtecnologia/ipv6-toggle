// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using IPv6Toggle.Core;

namespace IPv6Toggle.App;

/// <summary>Ícones "v6" desenhados por código: verde = ligado, cinza com risco = desligado, âmbar = parcial.</summary>
internal static class TrayIcons
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr handle);

    public static Icon Create(ToggleState state, int size)
    {
        size = Math.Max(16, size);
        using var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            var fill = state switch
            {
                ToggleState.On => Color.FromArgb(46, 158, 79),
                ToggleState.Partial => Color.FromArgb(224, 161, 0),
                ToggleState.Off => Color.FromArgb(107, 114, 128),
                _ => Color.FromArgb(156, 163, 175),
            };

            using (var path = RoundedRect(new RectangleF(0, 0, size - 1, size - 1), size * 0.22f))
            using (var brush = new SolidBrush(fill))
                g.FillPath(brush, path);

            using (var font = new Font("Segoe UI", size * 0.50f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(state == ToggleState.Unknown ? "?" : "v6", font, Brushes.White,
                    new RectangleF(0, 0, size, size * 1.04f), sf);

            if (state == ToggleState.Off)
            {
                // risco diagonal vermelho com contorno claro, para ficar legível em 16 px
                float w = Math.Max(2f, size / 8f);
                using var halo = new Pen(Color.White, w + 2) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                using var red = new Pen(Color.FromArgb(220, 38, 38), w) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                var a = new PointF(size * 0.14f, size * 0.86f);
                var b = new PointF(size * 0.86f, size * 0.14f);
                g.DrawLine(halo, a, b);
                g.DrawLine(red, a, b);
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
