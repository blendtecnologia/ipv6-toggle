#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-2.0-or-later
# Remove a extensão e devolve cada conexão ao ipv6.method que tinha antes. Sem sudo.
#   --keep-user-extensions  não restaura disable-user-extensions (útil ao trocar de versão)
set -euo pipefail
UUID="ipv6-toggle@blendtecnologia.com.br"
DEST="$HOME/.local/share/gnome-shell/extensions/$UUID"
CONF_DIR="${XDG_CONFIG_HOME:-$HOME/.config}/ipv6-toggle"
STATE_DIR="${XDG_STATE_HOME:-$HOME/.local/state}/ipv6-toggle"
KEEP_DUE=0; [ "${1:-}" = "--keep-user-extensions" ] && KEEP_DUE=1

gnome-extensions disable "$UUID" 2>/dev/null || true
CUR="$(gsettings get org.gnome.shell enabled-extensions 2>/dev/null || echo '[]')"
if printf '%s' "$CUR" | grep -q "'$UUID'"; then
  NEW="$(printf '%s' "$CUR" | sed -e "s/, '$UUID'//; s/'$UUID', //; s/'$UUID'//")"
  gsettings set org.gnome.shell enabled-extensions "$NEW"
fi

if [ -f "$DEST/bin/ipv6-toggle" ]; then
  echo "Restaurando ipv6.method original das conexões..."
  bash "$DEST/bin/ipv6-toggle" restore-all || echo "Aviso: restauração parcial; veja $STATE_DIR/original-methods"
fi

if [ "$KEEP_DUE" = 0 ] && [ -f "$STATE_DIR/prev-disable-user-extensions" ]; then
  gsettings set org.gnome.shell disable-user-extensions "$(cat "$STATE_DIR/prev-disable-user-extensions")"
  echo "disable-user-extensions restaurado para $(cat "$STATE_DIR/prev-disable-user-extensions")."
  rm -f "$STATE_DIR/prev-disable-user-extensions"
fi

LEFT=0
[ -s "$STATE_DIR/original-methods" ] && LEFT=1
[ -f "$STATE_DIR/prev-disable-user-extensions" ] && LEFT=1
rm -rf "$DEST"
if [ "$LEFT" = 1 ]; then
  echo "Mantive $STATE_DIR (há estado a preservar/conferir)."
else
  rm -rf "$STATE_DIR" "$CONF_DIR"
fi
[ -x /usr/local/libexec/ipv6-toggle-helper ] && echo "Auxiliar de kernel ainda instalado: rode helper/uninstall-helper.sh (pede sudo)."
echo "Extensão removida."
