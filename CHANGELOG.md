# Changelog

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/).
Linux e macOS têm versões independentes: Linux = campo `version` de
`linux/ipv6-toggle@blendtecnologia.com.br/metadata.json`; macOS = arquivo `macos/VERSION`.

## [Não lançado]

### Repositório
- Monorepo: extensão GNOME movida para `linux/` (com `git mv`, histórico preservado); nova pasta `macos/`.
- Makefile, README e LICENSE na raiz; workflows de CI (GitHub Actions) e `.gitlab-ci.yml` comentado.

### macOS 1 (novo)
- App de barra de menus em Swift/SwiftUI (`MenuBarExtra`, macOS 13+), bundle `br.com.blendtecnologia.ipv6toggle`, `LSUIElement`.
- Lê `networksetup -listnetworkserviceorder / -listallnetworkservices / -getinfo`; ignora VPNs, bridges,
  serviços desabilitados e serviços com IPv6 manual.
- Liga/desliga com `-setv6off` / `-setv6automatic` / `-setv6LinkLocal`, numa única autenticação de administrador
  (`osascript … with administrator privileges`, script como argumento — sem interpolação no AppleScript).
- Guarda o método original em `~/Library/Application Support/IPv6Toggle/original-methods.json`.
- "Abrir no login" via `SMAppService.mainApp`.
- `build.sh` (swift build + .app + assinatura ad-hoc + zip), `notarize.sh` (não testado).
- 26 testes XCTest (parse, plano, escape, controlador com runner falso); rodam no Linux.

## [Linux 1] — 2026-12-07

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
