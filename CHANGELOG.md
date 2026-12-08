# Changelog

Formato baseado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/).
A partir da 1.0.0, as três plataformas usam a **mesma versão**: `<Version>` em `windows/Directory.Build.props`,
`macos/VERSION` e `version-name` em `linux/ipv6-toggle@blendtecnologia.com.br/metadata.json`. O campo inteiro `version`
do metadata (exigido pelo GNOME) segue à parte: 1 = 1.0.0, 2 = 1.1.0.

## [Não lançado]

## [1.1.0] - 2026-12-08

### Resumo
- **Ícone novo "IP / v6" nas três plataformas**: verde = ligado, cinza com risco vermelho = desligado,
  âmbar = parcial, "?" = desconhecido. Só o ícone, sem texto ao lado, legível em 16 px.
- **Interruptor de verdade no menu do Mac**, como no menu de Wi-Fi: "IPv6", a explicação e um interruptor à direita.
  Cancelar a senha devolve o interruptor à posição anterior.
- **Versão e autor no menu**: "Versão: 1.1.0" e "Autor: Blend Tecnologia" no fim de "Detalhes técnicos", abrindo
  https://blendtecnologia.com.br.
- **Botão mais estreito no GNOME**: o ícone tem a mesma largura dos outros indicadores da barra.
- **"Somente link-local" conta como desligado** (macOS e Linux): só endereço fe80 não é IPv6 de internet. Ligar põe
  a rede em automático.
- **Correção do Wi-Fi no macOS 27**: com o Wi-Fi em link-local, o `networksetup` não mostra a linha `IPv6:`; agora o
  app lê o estado pelo sistema e não deixa o Wi-Fi de fora.
- Textos mais neutros: "Desligado: sua conexão usa só IPv4".
- README revisado, com seção de dúvidas comuns.

Detalhes abaixo.

### Ícone "IP / v6" nas três plataformas
- Novo ícone, igual no Linux, no macOS e no Windows: quadrado arredondado com **IP** em cima e **v6** embaixo.
  Verde = ligado, cinza com risco vermelho = desligado, âmbar = parcial, cinza claro com "?" = desconhecido.
  Legível em 16, 20, 24 e 32 px.
- **Substitui o rótulo só de texto** ("IPv6" / "IPv6 off" / "IPv6 ?") que estava em "Não lançado": a barra volta a
  mostrar só o ícone, sem texto.
- Desenho único em `tools/icon/make_icons.py`: extrai os contornos de Noto Sans (SIL OFL 1.1) e gera
  `tools/icon/ipv6-icon.json`, os SVGs do Linux, `IconGeometry.swift` (macOS) e `IconGeometry.g.cs` (Windows).
  O texto vai em contornos, então não depende de fonte instalada.
- Linux: `icons/ipv6-{on,off,mixed,unknown}.svg` coloridos (`St.Icon` + `Gio.FileIcon`); `check-pack.sh` e o lint exigem
  os 4 SVGs; removidos os estilos de texto da barra.
- macOS: `MenuBarIcon` desenha uma `NSImage` colorida por estado (sem texto) no rótulo do `MenuBarExtra`;
  removido `UIText.barText`; testes da geometria.
- Windows: `TrayIcons` desenha o mesmo ícone a partir de `IconGeometry`; `tools/make_icon.py` gera o `.ico` do exe
  com o mesmo desenho (ligado) em 16–256 px; testes da geometria.
- `docs/icone-estados.png` com os quatro estados.

### Menus e barra
- Linux: o botão da barra tinha 12 px a mais de largura que os indicadores do GNOME. O tema dá `padding: 0 6px` a todo
  `.system-status-icon` solto num `.panel-button`; os indicadores do próprio GNOME ficam num
  `.panel-status-indicators-box`, que zera esse padding. O ícone agora fica num box assim, com a mesma largura dos outros.
- "Detalhes técnicos" termina com **Versão: 1.1.0** e **Autor: Blend Tecnologia**; clicar em qualquer um abre
  https://blendtecnologia.com.br no navegador padrão. Linux: versão, autor e site vêm do `metadata.json`
  (`version-name`, novos `author` e `author-url`; `url` continua sendo o repositório). macOS: versão do bundle
  (`CFBundleShortVersionString`), `NSWorkspace.open`. Windows: versão do assembly, `Process.Start` com `UseShellExecute`.

### macOS (achado no primeiro teste num Mac real)
- Num Mac com macOS 27, `networksetup -getinfo "Wi-Fi"` com IPv6 em **Somente link-local** não imprime a linha `IPv6:`.
  O Wi-Fi ficava como "desconhecido", fora dos serviços gerenciados, e desligar o IPv6 não mexia justamente na conexão
  em uso. Agora, sem essa linha, o método vem do SystemConfiguration (`SystemConfigurationReader`, só leitura); a linha do
  `getinfo`, quando existe, continua valendo. Testes com leitor falso e um teste ao vivo opcional (`IPV6TOGGLE_LIVE=1`).

### "Somente link-local" conta como desligado (macOS e Linux)
- Um serviço com IPv6 em **Somente link-local** (macOS `LinkLocal`, NetworkManager `ipv6.method=link-local`) só tem
  endereço fe80 e não tem IPv6 de internet. Agora ele conta como **desligado**: aparece como
  "Desligado (somente rede local)", desligar não mexe nele e **ligar o põe em Automatic** (`-setv6automatic` / `auto`).
  O app nunca mais restaura link-local ao ligar. Antes, link-local contava como ligado, e ligar o restaurava.
- "Detalhes técnicos" mostra "LinkLocal = somente rede local" (macOS) e "method=link-local (somente rede local)" (Linux).
- Windows: sem mudança. A binding `ms_tcpip6` só liga ou desliga, não existe modo link-local.

### macOS: interruptor de verdade no menu
- O menu deixa o `MenuBarExtra` (SwiftUI, estilo `.menu`, que não mostra interruptor) e passa a ser AppKit nativo:
  `NSStatusItem` + `NSMenu`. A primeira linha é uma view própria no estilo do menu de Wi-Fi: **IPv6** e a explicação
  à esquerda, um `NSSwitch` à direita. O resto do menu não muda; o ícone da barra é o mesmo.
- `SwitchModel` (IPv6Core, testado): mudar a posição pelo código nunca dispara ação (sem "toggle fantasma"); só um
  clique do usuário liga/desliga, um por vez; senha cancelada ou leitura falha devolve o interruptor à posição anterior;
  parcial aparece ligado e desconhecido desligado, com uma linha dizendo o que o clique faz (`UIText.switchHint`).
- A leitura periódica continua com o menu aberto (timer no modo `.common`) e o menu relê o estado ao abrir.

### Textos e documentação
- Explicação do estado desligado nas três plataformas: "Desligado: sua conexão usa só IPv4".
- README da raiz e das plataformas revisados para o estado atual (ícone, interruptor no Mac, Versão/Autor,
  link-local), com a seção "Dúvidas comuns" (assinatura ad-hoc no Mac e como conferir o IPv6).
- Notas da release passam a incluir o resumo desta versão, tirado do CHANGELOG.
- Versão 1.1.0 nas três plataformas (`version` 2 no `metadata.json` do GNOME).

## [1.0.0] - 2026-12-08

Primeira release pública, com pacotes para Linux, macOS e Windows em
https://github.com/blendtecnologia/ipv6-toggle/releases/tag/v1.0.0.

### Release e distribuição
- Workflow `release.yml` (tag `v*` ou manual): extensão GNOME (zip) + auxiliar de kernel (tar.gz) no Ubuntu,
  app macOS universal com assinatura ad-hoc (zip), exe Windows x64 autocontido (zip), `SHA256SUMS.txt` e Release
  com notas em português (`.github/release-notes.md`). Confere que as três plataformas têm a mesma versão da tag.
- Nomes fixos dos assets: `IPv6Toggle-1.0.0-linux-gnome-extension.zip`, `IPv6Toggle-1.0.0-linux-kernel-helper.tar.gz`,
  `IPv6Toggle-1.0.0-macos-universal.zip`, `IPv6Toggle-1.0.0-windows-x64.zip`, `SHA256SUMS.txt`.
- README raiz para quem vai baixar: seção Download (links `/releases/latest/download/...`), instalação rápida
  por plataforma, status honesto dos testes e badges dos workflows.
- Versão unificada em 1.0.0: `macos/VERSION` 1 → 1.0.0; `metadata.json` ganha `version-name` "1.0.0" e `url`;
  tar.gz do auxiliar passa a `ipv6-toggle-helper-1.0.0.tar.gz`; zips locais: `IPv6Toggle-1.0.0-macos-universal.zip`
  e `IPv6Toggle-1.0.0-windows-x64.zip`.
- Actions atualizadas para versões em Node.js 24: `checkout@v7`, `setup-dotnet@v6`, `upload-artifact@v7`,
  `download-artifact@v8`.
- Autoria: "Samuel Edson / Blend Tecnologia" em licença, metadados e READMEs.

### Interface para leigos (as três plataformas)
- Menu em português simples, sem termos técnicos na vista principal: chave **IPv6** e uma linha explicando o estado
  ("Ligado: sua conexão usa IPv4 e IPv6", "Desligado: só IPv4. Útil com VPN para evitar vazamentos",
  "Parcial: desligado em algumas redes"), seção **Suas redes** com nome amigável e estado de cada rede,
  e submenu **Detalhes técnicos** com os valores crus, Abrir log e Atualizar.
- Erros em português claro ("Não foi possível desligar o IPv6. Tente de novo ou veja os detalhes técnicos.");
  o erro técnico fica nos detalhes.
- Textos centralizados por plataforma: `linux/.../ui.js` (módulo puro, 12 testes `node:test`),
  `macos/Sources/IPv6Core/UIText.swift` (32 testes no total) e `windows/src/IPv6Toggle.Core/UiText.cs` (92 testes no total).
- Linux: rótulos de acessibilidade, cores de estado que funcionam em tema claro e escuro.
- Linux (GNOME 50): o clique direito não chama mais `vfunc_event` do pai (inexistente no GNOME 50, gerava
  "Virtual function not implemented" no log a cada evento), e mudar a chave pelo código não dispara mais uma alternância.

### Windows (correção antes do lançamento)
- `app.manifest` tinha `--` dentro de um comentário XML (inválido): o Windows recusava iniciar o exe
  ("side-by-side configuration is incorrect"), detectado pelo teste de fumaça do CI. Manifesto corrigido (só ASCII)
  e novo teste `AppManifestTests` que valida o XML em qualquer SO.

### Repositório
- Monorepo: extensão GNOME movida para `linux/` (com `git mv`, histórico preservado); nova pasta `macos/`.
- Makefile, README e LICENSE na raiz; workflows de CI (GitHub Actions) e `.gitlab-ci.yml` comentado.
- Nova pasta `windows/`, alvos `windows-*` no Makefile raiz e workflow `.github/workflows/windows.yml`.

### macOS (novo)
- App de barra de menus em Swift/SwiftUI (`MenuBarExtra`, macOS 13+), bundle `br.com.blendtecnologia.ipv6toggle`, `LSUIElement`.
- Lê `networksetup -listnetworkserviceorder / -listallnetworkservices / -getinfo`; ignora VPNs, bridges,
  serviços desabilitados e serviços com IPv6 manual.
- Liga/desliga com `-setv6off` / `-setv6automatic` / `-setv6LinkLocal`, numa única autenticação de administrador
  (`osascript … with administrator privileges`, script como argumento — sem interpolação no AppleScript).
- Guarda o método original em `~/Library/Application Support/IPv6Toggle/original-methods.json`.
- "Abrir no login" via `SMAppService.mainApp`.
- `build.sh` (swift build + .app + assinatura ad-hoc + zip), `notarize.sh` (não testado).
- 32 testes XCTest (parse, textos da interface, plano, escape, controlador com runner falso); rodam no Linux.

### Windows (novo)
- App de bandeja (área de notificação) em C# .NET 8 / WinForms, Windows 10/11 x64; ícone "v6" desenhado por
  código (verde ligado, cinza com risco desligado, âmbar parcial).
- Clique esquerdo alterna; menu com estado por adaptador, Ligar, Desligar, Restaurar estado original,
  Iniciar com o Windows (`HKCU\...\Run`) e Sair.
- Lê a binding `ms_tcpip6` só de adaptadores físicos conectados (`Get-NetAdapter -Physical`); virtuais
  (Hyper-V, WSL, VPN) só via `%LOCALAPPDATA%\IPv6Toggle\config.json`.
- Alterna com `Enable/Disable-NetAdapterBinding` por um helper elevado (o próprio exe com `--apply on|off --if <ifIndex>`,
  UAC via `runas`), que aceita só números e revalida contra os adaptadores reais. Não usa `DisabledComponents`.
- Guarda o estado original em `%LOCALAPPDATA%\IPv6Toggle\original-state.json`.
- Biblioteca `IPv6Toggle.Core` com 92 testes xUnit; `build.ps1`, `Makefile` (cross-compile no Linux),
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
