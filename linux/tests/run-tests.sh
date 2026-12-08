#!/usr/bin/env bash
# shellcheck disable=SC2034  # $out é usado dentro de eval em check()
# Testa a lógica do backend com nmcli e /proc falsos (não toca rede real).
set -u
cd "$(dirname "$0")/.." || exit 1
T="$(mktemp -d)"; export FAKE_DIR="$T/nm" FAKE_PROC="$T/proc"
mkdir -p "$FAKE_DIR" "$T/config/ipv6-toggle" "$FAKE_PROC"/{all,default,lo,wlp0s20f3,br-664a}
for i in all default lo wlp0s20f3 br-664a; do echo 0 > "$FAKE_PROC/$i/disable_ipv6"; done
echo auto > "$FAKE_DIR/method.9f13"; echo auto > "$FAKE_DIR/method.5b23"; echo disabled > "$FAKE_DIR/method.ea20"
export NMCLI="$PWD/tests/fake-nmcli" IPV6_TOGGLE_PROC="$FAKE_PROC" IPV6_TOGGLE_HELPER=/nonexistent
export XDG_STATE_HOME="$T/state" XDG_CONFIG_HOME="$T/config"
B=ipv6-toggle@blendtecnologia.com.br/bin/ipv6-toggle
fail=0; check(){ if eval "$2"; then echo "ok   - $1"; else echo "FAIL - $1"; fail=1; fi; }
out="$($B status)"; check "estado inicial enabled" '[[ "$out" == *effective=enabled* ]]'
out="$($B toggle)"; check "toggle desliga" '[[ "$out" == *effective=disabled* ]]'
check "wifi method=disabled" '[ "$(cat $FAKE_DIR/method.9f13)" = disabled ]'
check "loopback intocado" '[ "$(cat $FAKE_DIR/method.5b23)" = auto ]'
check "original salvo" 'grep -q "^9f13	auto" $T/state/ipv6-toggle/original-methods'
$B disable >/dev/null; check "disable idempotente (1 linha)" '[ "$(wc -l < $T/state/ipv6-toggle/original-methods)" = 1 ]'
check "desired=disabled" '[ "$(cat $T/state/ipv6-toggle/desired)" = disabled ]'
echo auto > "$FAKE_DIR/method.9f13"; echo 0 > "$FAKE_PROC/wlp0s20f3/disable_ipv6"
$B enforce >/dev/null; check "enforce reaplica em conexão nova" '[ "$(cat $FAKE_DIR/method.9f13)" = disabled ]'
out="$($B toggle)"; check "toggle religa" '[[ "$out" == *effective=enabled* ]]'
check "método restaurado" '[ "$(cat $FAKE_DIR/method.9f13)" = auto ]'
check "estado original limpo" '[ ! -s $T/state/ipv6-toggle/original-methods ]'
echo 1 > "$FAKE_PROC/all/disable_ipv6"
out="$($B enable)"; check "aviso de sysctl manual sem helper" '[[ "$out" == *warning=*sysctl* ]]'
$B disable >/dev/null; $B restore-all; check "restore-all" '[ "$(cat $FAKE_DIR/method.9f13)" = auto ] && [ ! -f $T/state/ipv6-toggle/desired ]'
# --- modo híbrido (helper + pkexec falsos) ---
cat > "$T/pkexec" <<'X'
#!/usr/bin/env bash
"$@"
X
cat > "$T/helper" <<'X'
#!/usr/bin/env bash
[ "$#" -eq 1 ] || exit 2
case "$1" in disable) v=1;; enable) v=0;; status) exit 0;; *) exit 2;; esac
for i in all default lo wlp0s20f3 br-664a; do echo $v > "$FAKE_PROC/$i/disable_ipv6"; done
X
chmod +x "$T/pkexec" "$T/helper"
export IPV6_TOGGLE_PKEXEC="$T/pkexec" IPV6_TOGGLE_HELPER="$T/helper"
for i in all default lo wlp0s20f3 br-664a; do echo 0 > "$FAKE_PROC/$i/disable_ipv6"; done
out="$($B status)"; check "auto vira hybrid com helper" '[[ "$out" == *mode=hybrid* ]]'
$B disable >/dev/null; check "hybrid desliga kernel" '[ "$(cat $FAKE_PROC/all/disable_ipv6)" = 1 ] && [ "$(cat $FAKE_PROC/default/disable_ipv6)" = 1 ]'
check "hybrid desliga perfil NM" '[ "$(cat $FAKE_DIR/method.9f13)" = disabled ]'
echo 0 > "$FAKE_PROC/default/disable_ipv6"; $B enforce >/dev/null
check "enforce religa kernel=1" '[ "$(cat $FAKE_PROC/default/disable_ipv6)" = 1 ]'
out="$($B enable)"; check "hybrid religa tudo" '[[ "$out" == *effective=enabled* ]] && [ "$(cat $FAKE_PROC/all/disable_ipv6)" = 0 ] && [ "$(cat $FAKE_DIR/method.9f13)" = auto ]'
# --- link-local conta como desligado; ligar vai para auto (nunca restaura link-local) ---
export IPV6_TOGGLE_HELPER=/nonexistent
for i in all default lo wlp0s20f3 br-664a; do echo 0 > "$FAKE_PROC/$i/disable_ipv6"; done
: > "$T/state/ipv6-toggle/original-methods"; echo link-local > "$FAKE_DIR/method.9f13"
out="$($B status)"; check "link-local = desligado" '[[ "$out" == *effective=disabled* ]]'
$B disable >/dev/null; check "desligar não mexe em link-local" '[ "$(cat $FAKE_DIR/method.9f13)" = link-local ] && [ ! -s $T/state/ipv6-toggle/original-methods ]'
out="$($B enable)"; check "ligar põe link-local em auto" '[ "$(cat $FAKE_DIR/method.9f13)" = auto ] && [[ "$out" == *effective=enabled* ]]'
printf '9f13\tlink-local\tNome 9f13\n' > "$T/state/ipv6-toggle/original-methods"; echo disabled > "$FAKE_DIR/method.9f13"; echo 1 > "$FAKE_PROC/wlp0s20f3/disable_ipv6"
$B enable >/dev/null; check "original link-local volta como auto" '[ "$(cat $FAKE_DIR/method.9f13)" = auto ]'
echo "BACKEND=nm" > "$XDG_CONFIG_HOME/ipv6-toggle/config"
out="$($B status)"; check "config nm força modo nm" '[[ "$out" == *mode=nm* ]]'
echo 'BACKEND=$(touch /tmp/pwned)' > "$XDG_CONFIG_HOME/ipv6-toggle/config"; rm -f /tmp/pwned
out="$($B status)"; check "config não é executado" '[ ! -e /tmp/pwned ] && [[ "$out" == *backend=auto* ]]'
rm -rf "$T"; exit $fail
