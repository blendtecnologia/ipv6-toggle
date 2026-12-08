#!/usr/bin/env bash
# Remove o helper de kernel (precisa sudo). O backend "auto" volta a usar só o NetworkManager.
set -euo pipefail
sudo rm -f /usr/local/libexec/ipv6-toggle-helper /usr/share/polkit-1/actions/br.com.blendtecnologia.ipv6toggle.policy
sudo rmdir --ignore-fail-on-non-empty /usr/local/libexec 2>/dev/null || true
echo "Helper removido."
