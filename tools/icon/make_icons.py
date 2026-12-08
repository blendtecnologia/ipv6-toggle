#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-2.0-or-later
# © 2026 Samuel Edson / Blend Tecnologia
"""Fonte única do ícone "IP / v6" das três plataformas.

Extrai os contornos de "IP", "v6" e "?" da fonte Noto Sans (variável, wght 900, wdth 87; SIL OFL 1.1),
achata as curvas em polígonos, monta o desenho numa grade de 32×32 e grava:
  tools/icon/ipv6-icon.json                                  geometria + cores (lida por render.py / make_icon.py)
  linux/ipv6-toggle@blendtecnologia.com.br/icons/ipv6-*.svg  um SVG por estado (texto já em contornos)
  macos/Sources/IPv6Core/IconGeometry.swift                  mesma geometria em Swift
  windows/src/IPv6Toggle.Core/IconGeometry.g.cs              mesma geometria em C#
Os arquivos gerados são versionados: só é preciso rodar de novo para mudar o desenho.
Uso: python3 tools/icon/make_icons.py [--font /caminho/NotoSans-VariableFont_wdth,wght.ttf]
Requer fontTools (pip install fonttools)."""
import argparse, json, os, sys
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer
from fontTools.pens.basePen import BasePen

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DEFAULT_FONTS = [
    "/usr/share/fonts/truetype/sand-box/google/Noto Sans/NotoSans-VariableFont_wdth,wght.ttf",
    "/usr/share/fonts/truetype/noto/NotoSans-VariableFont_wdth,wght.ttf",
]
S = 32.0                    # grade do desenho
RADIUS = 0.22 * S           # cantos do quadrado (igual ao ícone antigo)
STATES = {                  # estado: cor de fundo, desenho, risco
    "on":      {"fill": "#2E9E4F", "glyph": "IPv6", "slash": False},
    "off":     {"fill": "#6B7280", "glyph": "IPv6", "slash": True},
    "mixed":   {"fill": "#E0A100", "glyph": "IPv6", "slash": False},
    "unknown": {"fill": "#9CA3AF", "glyph": "?",    "slash": False},
}
TEXT = "#FFFFFF"
SLASH = {"from": [0.14 * S, 0.86 * S], "to": [0.86 * S, 0.14 * S], "width": S / 8, "halo": S / 8 + 3,
         "color": "#DC2626", "haloColor": "#FFFFFF"}


class FlatPen(BasePen):
    """Grava contornos como listas de pontos, com as curvas achatadas."""
    STEPS = 8

    def __init__(self, glyphset, dx):
        super().__init__(glyphset)
        self.dx, self.contours, self.cur = dx, [], None

    def _pt(self, p):
        return (p[0] + self.dx, p[1])

    def _moveTo(self, p):
        self.cur = [self._pt(p)]

    def _lineTo(self, p):
        self.cur.append(self._pt(p))

    def _qCurveToOne(self, p1, p2):
        p0 = self.cur[-1]; p1 = self._pt(p1); p2 = self._pt(p2)
        for i in range(1, self.STEPS + 1):
            t = i / self.STEPS; u = 1 - t
            self.cur.append((u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0],
                             u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1]))

    def _curveToOne(self, p1, p2, p3):
        p0 = self.cur[-1]; p1 = self._pt(p1); p2 = self._pt(p2); p3 = self._pt(p3)
        for i in range(1, self.STEPS + 1):
            t = i / self.STEPS; u = 1 - t
            self.cur.append(tuple(u**3 * p0[k] + 3 * u * u * t * p1[k] + 3 * u * t * t * p2[k] + t**3 * p3[k] for k in (0, 1)))

    def _closePath(self):
        if len(self.cur) > 1 and self.cur[0] == self.cur[-1]:
            self.cur.pop()
        if len(self.cur) >= 3:
            self.contours.append(self.cur)
        self.cur = None

    _endPath = _closePath


def outline(font, text):
    gs, cmap, hmtx = font.getGlyphSet(), font.getBestCmap(), font["hmtx"]
    x, contours = 0, []
    for ch in text:
        name = cmap[ord(ch)]
        pen = FlatPen(gs, x)
        gs[name].draw(pen)
        contours += pen.contours
        x += hmtx[name][0]
    return contours


def bbox(contours):
    xs = [p[0] for c in contours for p in c]; ys = [p[1] for c in contours for p in c]
    return min(xs), min(ys), max(xs), max(ys)


def place(contours, k, cx, cy):
    """Escala k, centraliza a tinta em (cx, cy) e inverte o eixo y (fonte: y para cima; ícone: y para baixo)."""
    x0, y0, x1, y1 = bbox(contours)
    mx, my = (x0 + x1) / 2, (y0 + y1) / 2
    return [[(round(cx + (p[0] - mx) * k, 3), round(cy - (p[1] - my) * k, 3)) for p in c] for c in contours]


def layout(font):
    pad, gap, vpad = 0.09 * S, 0.07 * S, 0.08 * S
    inner_w = S - 2 * pad
    line_h = (S - 2 * vpad - gap) / 2
    top, bot = outline(font, "IP"), outline(font, "v6")
    dims = [(b[2] - b[0], b[3] - b[1]) for b in (bbox(top), bbox(bot))]
    k = min(min(inner_w / w, line_h / h) for w, h in dims)   # mesma escala nas duas linhas
    ipv6 = place(top, k, S / 2, vpad + line_h / 2) + place(bot, k, S / 2, S - vpad - line_h / 2)
    q = outline(font, "?")
    b = bbox(q)
    kq = min(inner_w / (b[2] - b[0]), 0.62 * S / (b[3] - b[1]))
    return {"IPv6": ipv6, "?": place(q, kq, S / 2, S / 2)}


def svg(state, glyphs):
    st = STATES[state]
    d = " ".join("M" + " L".join(f"{x:g},{y:g}" for x, y in c) + " Z" for c in glyphs[st["glyph"]])
    parts = [
        f'<svg xmlns="http://www.w3.org/2000/svg" width="32" height="32" viewBox="0 0 32 32">',
        f'  <!-- IPv6 Toggle: estado "{state}". Gerado por tools/icon/make_icons.py; não edite à mão. -->',
        f'  <rect x="0" y="0" width="32" height="32" rx="{RADIUS:g}" ry="{RADIUS:g}" fill="{st["fill"]}"/>',
        f'  <path fill="{TEXT}" fill-rule="evenodd" d="{d}"/>',
    ]
    if st["slash"]:
        (ax, ay), (bx, by) = SLASH["from"], SLASH["to"]
        for color, w in ((SLASH["haloColor"], SLASH["halo"]), (SLASH["color"], SLASH["width"])):
            parts.append(f'  <line x1="{ax:g}" y1="{ay:g}" x2="{bx:g}" y2="{by:g}" stroke="{color}" '
                         f'stroke-width="{w:g}" stroke-linecap="round"/>')
    parts.append("</svg>")
    return "\n".join(parts) + "\n"


def rgb(hexcolor):
    h = hexcolor.lstrip("#"); return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def swift(glyphs):
    def arr(cs):
        return "[\n" + ",\n".join("        [" + ", ".join(f"P({x:g}, {y:g})" for x, y in c) + "]" for c in cs) + ",\n    ]"
    st = "\n".join(
        f'        case .{s}: return IconStyle(fill: RGB({",".join(str(v) for v in rgb(v["fill"]))}), '
        f'glyph: .{"ipv6" if v["glyph"] == "IPv6" else "question"}, slash: {str(v["slash"]).lower()})'
        for s, v in (("enabled", STATES["on"]), ("disabled", STATES["off"]), ("mixed", STATES["mixed"]), ("unknown", STATES["unknown"])))
    a, b = SLASH["from"], SLASH["to"]
    return f"""// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
// GERADO por tools/icon/make_icons.py: não edite à mão.
// Ícone "IP / v6" numa grade de {S:g}×{S:g} (y para baixo). Contornos de Noto Sans (SIL OFL 1.1), achatados
// em polígonos; preencher com a regra par-ímpar (even-odd) para os furos do "P" e do "6".

public struct IconPoint: Equatable, Sendable {{
    public let x: Double, y: Double
    public init(_ x: Double, _ y: Double) {{ self.x = x; self.y = y }}
}}

public struct RGB: Equatable, Sendable {{
    public let r: Int, g: Int, b: Int
    public init(_ r: Int, _ g: Int, _ b: Int) {{ self.r = r; self.g = g; self.b = b }}
}}

public enum IconGlyph: Sendable {{ case ipv6, question }}

public struct IconStyle: Equatable, Sendable {{
    public let fill: RGB
    public let glyph: IconGlyph
    public let slash: Bool
}}

private typealias P = IconPoint

public enum IconGeometry {{
    public static let size: Double = {S:g}
    public static let cornerRadius: Double = {RADIUS:g}
    public static let text = RGB(255, 255, 255)
    public static let slashFrom = IconPoint({a[0]:g}, {a[1]:g})
    public static let slashTo = IconPoint({b[0]:g}, {b[1]:g})
    public static let slashWidth: Double = {SLASH["width"]:g}
    public static let slashHaloWidth: Double = {SLASH["halo"]:g}
    public static let slashColor = RGB({",".join(str(v) for v in rgb(SLASH["color"]))})
    public static let slashHaloColor = RGB(255, 255, 255)

    public static func style(_ s: OverallState) -> IconStyle {{
        switch s {{
{st}
        }}
    }}

    public static func contours(_ g: IconGlyph) -> [[IconPoint]] {{
        switch g {{
        case .ipv6: return ipv6
        case .question: return question
        }}
    }}

    static let ipv6: [[IconPoint]] = {arr(glyphs["IPv6"])}

    static let question: [[IconPoint]] = {arr(glyphs["?"])}
}}
"""


def csharp(glyphs):
    def arr(cs):
        return "new[]\n    {\n" + "\n".join(
            "        new float[] { " + ", ".join(f"{v:g}f" for x, y in c for v in (x, y)) + " }," for c in cs) + "\n    }"
    a, b = SLASH["from"], SLASH["to"]
    def st(v):
        r, g, bb = rgb(v["fill"])
        return f'new IconStyle({r}, {g}, {bb}, {"IconGlyph.IPv6" if v["glyph"] == "IPv6" else "IconGlyph.Question"}, {str(v["slash"]).lower()})'
    return f"""// SPDX-License-Identifier: GPL-2.0-or-later
// © 2026 Samuel Edson / Blend Tecnologia
// GERADO por tools/icon/make_icons.py: não edite à mão.
// Ícone "IP / v6" numa grade de {S:g}×{S:g} (y para baixo). Contornos de Noto Sans (SIL OFL 1.1), achatados
// em polígonos (x0, y0, x1, y1, ...); preencher com a regra par-ímpar (FillMode.Alternate).
namespace IPv6Toggle.Core;

public enum IconGlyph {{ IPv6, Question }}

public sealed record IconStyle(int R, int G, int B, IconGlyph Glyph, bool Slash);

public static class IconGeometry
{{
    public const float Size = {S:g}f;
    public const float CornerRadius = {RADIUS:g}f;
    public const float SlashX1 = {a[0]:g}f, SlashY1 = {a[1]:g}f, SlashX2 = {b[0]:g}f, SlashY2 = {b[1]:g}f;
    public const float SlashWidth = {SLASH["width"]:g}f, SlashHaloWidth = {SLASH["halo"]:g}f;
    public static readonly (int R, int G, int B) SlashColor = ({", ".join(str(v) for v in rgb(SLASH["color"]))});

    public static IconStyle Style(ToggleState s) => s switch
    {{
        ToggleState.On => {st(STATES["on"])},
        ToggleState.Off => {st(STATES["off"])},
        ToggleState.Partial => {st(STATES["mixed"])},
        _ => {st(STATES["unknown"])},
    }};

    public static float[][] Contours(IconGlyph g) => g == IconGlyph.IPv6 ? IPv6 : Question;

    private static readonly float[][] IPv6 = {arr(glyphs["IPv6"])};

    private static readonly float[][] Question = {arr(glyphs["?"])};
}}
"""


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--font", default=next((f for f in DEFAULT_FONTS if os.path.exists(f)), None))
    a = ap.parse_args()
    if not a.font or not os.path.exists(a.font):
        sys.exit("Noto Sans variável não encontrada; passe --font (https://fonts.google.com/noto/specimen/Noto+Sans)")
    font = instancer.instantiateVariableFont(TTFont(a.font), {"wght": 900, "wdth": 87})
    glyphs = layout(font)
    data = {"size": S, "cornerRadius": RADIUS, "text": TEXT, "states": STATES, "slash": SLASH,
            "glyphs": glyphs, "font": "Noto Sans wght 900 wdth 87 (SIL OFL 1.1)"}
    out = {
        "tools/icon/ipv6-icon.json": json.dumps(data, separators=(",", ":")) + "\n",
        "macos/Sources/IPv6Core/IconGeometry.swift": swift(glyphs),
        "windows/src/IPv6Toggle.Core/IconGeometry.g.cs": csharp(glyphs),
    }
    for s in STATES:
        out[f"linux/ipv6-toggle@blendtecnologia.com.br/icons/ipv6-{s}.svg"] = svg(s, glyphs)
    for rel, text in out.items():
        p = os.path.join(ROOT, rel); os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, "w", encoding="utf-8") as f:
            f.write(text)
        print("gerado", rel)


if __name__ == "__main__":
    main()
