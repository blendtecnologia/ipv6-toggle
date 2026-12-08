#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-2.0-or-later
# © 2026 Samuel Edson / Blend Tecnologia
"""Gera assets/ipv6toggle.ico (ícone do .exe): quadrado verde arredondado com "v6" branco.
Requer Pillow e uma fonte TrueType bold (DejaVu/Liberation). Uso: python3 tools/make_icon.py"""
from PIL import Image, ImageDraw, ImageFont
import os, sys

FONTS = [
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
    "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
    "C:/Windows/Fonts/segoeuib.ttf",
]
font_path = next((f for f in FONTS if os.path.exists(f)), None)
if not font_path:
    sys.exit("Nenhuma fonte bold encontrada")

def render(size: int) -> Image.Image:
    s = size * 4  # supersampling
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, s - 1, s - 1], radius=int(s * 0.22), fill=(46, 158, 79, 255))
    font = ImageFont.truetype(font_path, int(s * 0.58))
    bbox = d.textbbox((0, 0), "v6", font=font)
    w, h = bbox[2] - bbox[0], bbox[3] - bbox[1]
    d.text(((s - w) / 2 - bbox[0], (s - h) / 2 - bbox[1]), "v6", font=font, fill=(255, 255, 255, 255))
    return img.resize((size, size), Image.LANCZOS)

out = os.path.join(os.path.dirname(__file__), "..", "assets", "ipv6toggle.ico")
sizes = [16, 24, 32, 48, 64, 128, 256]
imgs = [render(s) for s in sizes]
imgs[-1].save(out, format="ICO", sizes=[(s, s) for s in sizes], append_images=imgs[:-1])
print("ok", os.path.abspath(out))
