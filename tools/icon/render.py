# SPDX-License-Identifier: GPL-2.0-or-later
# © 2026 Samuel Edson / Blend Tecnologia
"""Desenha o ícone "IP / v6" com Pillow a partir de tools/icon/ipv6-icon.json (mesmo desenho do Windows e do macOS).
Uso: from render import render; render("on", 32) -> PIL.Image RGBA"""
import json, os
from PIL import Image, ImageChops, ImageDraw

_DATA = None


def data():
    global _DATA
    if _DATA is None:
        with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "ipv6-icon.json"), encoding="utf-8") as f:
            _DATA = json.load(f)
    return _DATA


def _rgb(h):
    h = h.lstrip("#"); return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def render(state: str, size: int, ss: int = 8) -> Image.Image:
    d = data()
    st = d["states"][state]
    s = size * ss
    k = s / d["size"]
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle([0, 0, s - 1, s - 1], radius=round(d["cornerRadius"] * k), fill=_rgb(st["fill"]) + (255,))
    # par-ímpar: cada contorno inverte a máscara (furos do "P" e do "6")
    mask = Image.new("L", (s, s), 0)
    for c in d["glyphs"][st["glyph"]]:
        m = Image.new("L", (s, s), 0)
        ImageDraw.Draw(m).polygon([(x * k, y * k) for x, y in c], fill=255)
        mask = ImageChops.logical_xor(mask.convert("1"), m.convert("1")).convert("L")
    img.paste(Image.new("RGBA", (s, s), _rgb(d["text"]) + (255,)), (0, 0), mask)
    if st["slash"]:
        sl = d["slash"]
        a = tuple(v * k for v in sl["from"]); b = tuple(v * k for v in sl["to"])
        for color, w in ((sl["haloColor"], sl["halo"]), (sl["color"], sl["width"])):
            w = round(w * k)
            draw.line([a, b], fill=_rgb(color) + (255,), width=w)
            for p in (a, b):   # pontas redondas
                draw.ellipse([p[0] - w / 2, p[1] - w / 2, p[0] + w / 2, p[1] + w / 2], fill=_rgb(color) + (255,))
    return img.resize((size, size), Image.BOX)
