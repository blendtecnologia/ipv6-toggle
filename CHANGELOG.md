# Changelog

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/).
Cada plataforma tem versão independente: Linux = campo `version` de
`linux/ipv6-toggle@blendtecnologia.com.br/metadata.json`; macOS = arquivo `macos/VERSION`;
Windows = `<Version>` em `windows/Directory.Build.props`.

## [Não lançado]

### Windows (correção)
- `app.manifest` tinha `--` dentro de um comentário XML (inválido): o Windows recusava iniciar o exe
  ("side-by-side configuration is incorrect"), detectado pelo teste de fumaça do CI. Manifesto corrigido (só ASCII)
  e novo teste `AppManifestTests` que valida o XML em qualquer SO.

### Repositório
- Monorepo: extensão GNOME movida para `linux/` (com `git mv`, histórico preservado); nova pasta `macos/`.
- Makefile, README e LICENSE na raiz; workflows de CI (GitHub Actions) e `.gitlab-ci.yml` comentado.
- Nova pasta `windows/`, alvos `windows-*` no Makefile raiz e workflow `.github/workflows/windows.yml`.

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

### Windows 1.0.0 (novo)
- App de bandeja (área de notificação) em C# .NET 8 / WinForms, Windows 10/11 x64; ícone "v6" desenhado por
  código (verde ligado, cinza com risco desligado, âmbar parcial).
- Clique esquerdo alterna; menu com estado por adaptador, Ligar, Desligar, Restaurar estado original,
  Iniciar com o Windows (`HKCU\...\Run`) e Sair.
- Lê a binding `ms_tcpip6` só de adaptadores físicos conectados (`Get-NetAdapter -Physical`); virtuais
  (Hyper-V, WSL, VPN) só via `%LOCALAPPDATA%\IPv6Toggle\config.json`.
- Alterna com `Enable/Disable-NetAdapterBinding` por um helper elevado (o próprio exe com `--apply on|off --if <ifIndex>`,
  UAC via `runas`), que aceita só números e revalida contra os adaptadores reais. Não usa `DisabledComponents`.
- Guarda o estado original em `%LOCALAPPDATA%\IPv6Toggle\original-state.json`.
- Biblioteca `IPv6Toggle.Core` com 82 testes xUnit; `build.ps1`, `Makefile` (cross-compile no Linux),
  exe único autocontido + zip + SHA-256. Ainda não executado num Windows real.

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
