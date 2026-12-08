#!/usr/bin/env bash
# Instala o helper de kernel (precisa sudo UMA vez). Depois disso o backend "auto"
# (padrão) passa a combinar NetworkManager + kernel sem pedir senha.
set -euo pipefail
cd "$(dirname "$0")"
sudo install -D -o root -g root -m 0755 ipv6-toggle-helper /usr/local/libexec/ipv6-toggle-helper
sudo install -D -o root -g root -m 0644 br.com.blendtecnologia.ipv6toggle.policy /usr/share/polkit-1/actions/br.com.blendtecnologia.ipv6toggle.policy
echo "Helper instalado:"
ls -l /usr/local/libexec/ipv6-toggle-helper /usr/share/polkit-1/actions/br.com.blendtecnologia.ipv6toggle.policy
echo "Teste (não deve pedir senha numa sessão gráfica local):"
pkexec /usr/local/libexec/ipv6-toggle-helper status || echo "pkexec falhou — veja o README"
