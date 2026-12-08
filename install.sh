#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-2.0-or-later
# Instala a extensão "IPv6 Toggle" só para o usuário atual. NÃO usa sudo e NÃO mexe na rede:
# nada muda até você clicar no ícone.
#   ./install.sh                 instala a partir da pasta do repositório
#   ./install.sh --zip ARQ.zip   instala a partir do zip gerado por "make pack"
set -euo pipefail
UUID="ipv6-toggle@blendtecnologia.com.br"
LEGACY_UUIDS=("ipv6-toggle@movida.local")
ROOT="$(cd "$(dirname "$0")" && pwd)"
EXT_BASE="$HOME/.local/share/gnome-shell/extensions"
DEST="$EXT_BASE/$UUID"
CONF_DIR="${XDG_CONFIG_HOME:-$HOME/.config}/ipv6-toggle"
STATE_DIR="${XDG_STATE_HOME:-$HOME/.local/state}/ipv6-toggle"

ZIP=""
if [ "${1:-}" = "--zip" ]; then ZIP="${2:?informe o caminho do zip}"; fi

command -v nmcli >/dev/null || { echo "nmcli não encontrado"; exit 1; }
VER="$(gnome-shell --version 2>/dev/null | grep -oE '[0-9]+' | head -n1 || true)"
echo "GNOME Shell detectado: ${VER:-?}"
if [ -n "$VER" ] && { [ "$VER" -lt 45 ] || [ "$VER" -gt 50 ]; }; then
  echo "Aviso: versão $VER fora da faixa testada (45–50)."
fi

remove_from_enabled() { # $1 uuid
  local cur new
  cur="$(gsettings get org.gnome.shell enabled-extensions 2>/dev/null || echo '[]')"
  printf '%s' "$cur" | grep -q "'$1'" || return 0
  new="$(printf '%s' "$cur" | sed -e "s/, '$1'//; s/'$1', //; s/'$1'//")"
  gsettings set org.gnome.shell enabled-extensions "$new"
}

# Migração de UUIDs antigos: restaura o que a versão antiga mudou nas conexões e remove-a.
# O estado (~/.local/state/ipv6-toggle) é compartilhado e preservado, inclusive o valor
# anterior de disable-user-extensions — que NÃO é revertido aqui.
for old in "${LEGACY_UUIDS[@]}"; do
  if [ -d "$EXT_BASE/$old" ]; then
    echo "Migrando versão antiga $old..."
    [ -f "$EXT_BASE/$old/bin/ipv6-toggle" ] && bash "$EXT_BASE/$old/bin/ipv6-toggle" restore-all || true
    gnome-extensions disable "$old" 2>/dev/null || true
    rm -rf "${EXT_BASE:?}/$old"
  fi
  remove_from_enabled "$old"
done

[ -e "$DEST" ] && { echo "Substituindo $DEST (estado salvo é mantido)."; rm -rf "$DEST"; }
mkdir -p "$DEST" "$CONF_DIR" "$STATE_DIR"
if [ -n "$ZIP" ]; then
  if command -v unzip >/dev/null; then unzip -q -o "$ZIP" -d "$DEST"
  else python3 -c 'import sys,zipfile; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])' "$ZIP" "$DEST"; fi
else
  cp -r "$ROOT/$UUID/." "$DEST/"
fi
[ -f "$DEST/metadata.json" ] || { echo "Instalação inválida: falta metadata.json"; exit 1; }
chmod 0755 "$DEST/bin/ipv6-toggle"
[ -f "$CONF_DIR/config" ] || echo "BACKEND=auto" > "$CONF_DIR/config"

# O Ubuntu pode vir com "disable-user-extensions=true", que impede QUALQUER extensão em
# ~/.local de carregar. Guardamos o valor antigo para o uninstall.sh restaurar.
DUE="$(gsettings get org.gnome.shell disable-user-extensions 2>/dev/null || echo false)"
if [ "$DUE" = "true" ]; then
  [ -f "$STATE_DIR/prev-disable-user-extensions" ] || echo true > "$STATE_DIR/prev-disable-user-extensions"
  gsettings set org.gnome.shell disable-user-extensions false
  echo "disable-user-extensions estava true; mudei para false (o uninstall.sh restaura)."
fi

if [ ! -f "$STATE_DIR/snapshot-antes-da-instalacao.txt" ]; then
  {
    echo "# $(date '+%F %T') estado antes da instalação"
    nmcli -t -f NAME,UUID,TYPE,DEVICE connection show --active
    for u in $(nmcli -t -f UUID connection show --active); do
      echo "$u ipv6.method=$(nmcli -g ipv6.method connection show "$u")"
    done
    for f in /proc/sys/net/ipv6/conf/*/disable_ipv6; do echo "$f=$(cat "$f")"; done
  } > "$STATE_DIR/snapshot-antes-da-instalacao.txt" 2>&1 || true
fi

if gnome-extensions enable "$UUID" 2>/dev/null; then
  echo "Extensão habilitada."
else
  CUR="$(gsettings get org.gnome.shell enabled-extensions)"
  if ! printf '%s' "$CUR" | grep -q "'$UUID'"; then
    if [ "$CUR" = "@as []" ] || [ "$CUR" = "[]" ]; then NEW="['$UUID']"; else NEW="${CUR%]}, '$UUID']"; fi
    gsettings set org.gnome.shell enabled-extensions "$NEW"
  fi
  echo "Extensão registrada. No Wayland, saia da sessão e entre de novo para o ícone aparecer."
fi
echo "Pronto: $DEST"
