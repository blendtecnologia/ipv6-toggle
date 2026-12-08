#!/usr/bin/env python3
# SPDX-License-Identifier: GPL-2.0-or-later
# © 2026 Samuel Edson / Blend Tecnologia
"""Gera assets/ipv6toggle.ico (ícone do .exe): o mesmo desenho "IP / v6" da bandeja, no estado ligado (verde).
A geometria vem de tools/icon/ipv6-icon.json (gerado por tools/icon/make_icons.py). Requer Pillow.
Uso: python3 tools/make_icon.py"""
import os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "tools", "icon"))
from render import render  # noqa: E402

out = os.path.join(HERE, "..", "assets", "ipv6toggle.ico")
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
imgs = [render("on", s) for s in sizes]
imgs[-1].save(out, format="ICO", sizes=[(s, s) for s in sizes], append_images=imgs[:-1])
print("ok", os.path.abspath(out))
