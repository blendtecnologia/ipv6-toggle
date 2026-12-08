# Changelog

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/).
A versão é o campo `version` do `metadata.json`.

## [1] — 2026-12-07

### Adicionado
- Indicador na barra superior: clique esquerdo liga/desliga o IPv6; clique direito mostra o
  estado por conexão (método do NM e `disable_ipv6` do kernel) e túneis (`ppp*`, `fctvpn*`, `tun*`).
- Backend `bin/ipv6-toggle` (bash + nmcli, sem root) com modos `auto`, `nm`, `sysctl` e híbrido.
- Guarda o `ipv6.method` original de cada conexão e restaura ao religar/desinstalar.
- Reaplica o "desligado" ao trocar de rede (sinal do NetworkManager via D-Bus).
- Auxiliar de kernel opcional (`helper/`, pkexec + ação polkit
  `br.com.blendtecnologia.ipv6toggle.run`), instalado à parte com sudo.
- `install.sh`/`uninstall.sh` reversíveis (inclui `disable-user-extensions` do Ubuntu) e migração
  do UUID antigo `ipv6-toggle@movida.local`.
- Makefile (`pack`, `pack-helper`, `install`, `uninstall`, `test`, `lint`), testes com nmcli falso.
- UUID `ipv6-toggle@blendtecnologia.com.br`, GNOME Shell 45–50.
