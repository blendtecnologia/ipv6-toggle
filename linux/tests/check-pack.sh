#!/usr/bin/env bash
# Confere a estrutura do zip gerado por "make pack".
set -eu
Z="$1"; fail=0
list="$(unzip -Z1 "$Z")"
for f in metadata.json extension.js ui.js stylesheet.css bin/ipv6-toggle; do
  if printf '%s\n' "$list" | grep -qx "$f"; then echo "ok   - zip contém $f"; else echo "FAIL - zip sem $f"; fail=1; fi
done
if printf '%s\n' "$list" | grep -q '^helper/\|ipv6-toggle-helper$\|\.policy$'; then echo "FAIL - auxiliar dentro do zip"; fail=1; else echo "ok   - auxiliar fora do zip"; fi
if printf '%s\n' "$list" | grep -q '^icons/'; then echo "FAIL - icons/ no zip (a barra usa só texto)"; fail=1; else echo "ok   - sem icons/ no zip"; fi
uuid="$(unzip -p "$Z" metadata.json | python3 -c 'import json,sys;print(json.load(sys.stdin)["uuid"])')"
[ "$uuid" = "ipv6-toggle@blendtecnologia.com.br" ] && echo "ok   - uuid $uuid" || { echo "FAIL - uuid $uuid"; fail=1; }
exit $fail
