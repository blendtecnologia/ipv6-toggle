# IPv6 Toggle — macOS

> Parte do monorepo [IPv6 Toggle](../README.md). Versão Linux: [../linux/README.md](../linux/README.md).

App de **barra de menus** (macOS 13 Ventura ou mais novo) que liga/desliga o IPv6 dos serviços de rede
físicos (Wi-Fi, Ethernet, adaptadores USB/Thunderbolt) e mostra o estado. Swift + AppKit (`NSStatusItem` + `NSMenu` nativo),
sem ícone no Dock (`LSUIElement`). Bundle ID: `br.com.blendtecnologia.ipv6toggle`.

> ⚠️ **Status honesto:** compilado, testado e aberto num Mac real (macOS 27, Apple Silicon), com a leitura do
> `networksetup` conferida (achou o caso do Wi-Fi em link-local sem a linha `IPv6:`). No CI (macOS do GitHub), compila
> como binário universal (arm64 + x86_64), passa nos 47 testes XCTest da lógica (`IPv6Core`) e o `build.sh` gera e assina
> (ad-hoc) o `.app`. **Ainda a conferir em uso:** o interruptor do menu com o diálogo de administrador, o `SMAppService`
> (Abrir no login) e o `notarize.sh`.

## Como aparece

| Barra de menus | Significado |
|---|---|
| ícone **IP / v6** verde | IPv6 ligado (Automatic) em todos os serviços gerenciados |
| cinza com risco vermelho | IPv6 desligado: Off ou **Somente link-local** ("somente rede local": só endereço fe80, sem IPv6 de internet) |
| âmbar | misto (alguns ligados, outros desligados) |
| cinza claro com "?" | desconhecido (erro ao ler o `networksetup`) |

Só o ícone, colorido e sem texto, desenhado em código (`MenuBarIcon` em `App.swift`) a partir de
`Sources/IPv6Core/IconGeometry.swift`, que é gerado por `../tools/icon/make_icons.py`.

Clicar abre um menu nativo. A primeira linha é como a do menu de Wi-Fi do macOS: **IPv6** em negrito, um
**interruptor** (`NSSwitch`) à direita e, embaixo, a explicação do estado ("Ligado: sua conexão usa IPv4 e IPv6",
"Desligado: só IPv4. Útil com VPN para evitar vazamentos", "Parcial: desligado em algumas redes"). No estado parcial o
interruptor aparece ligado e a linha diz "Desligue para tirar o IPv6 de todas as redes."; no desconhecido, aparece
desligado ("Ligue para tentar ativar o IPv6 em todas as redes."). Só o clique do usuário liga ou desliga: atualizar o
menu pelo código nunca dispara a ação, e se a senha de administrador for cancelada o interruptor volta para onde estava
(regras em `Sources/IPv6Core/SwitchModel.swift`, com testes). Depois vêm **Suas redes**
(por exemplo `Wi-Fi: Desligado`), o submenu **Detalhes técnicos** (valores crus do `networksetup`, Atualizar e, no fim, **Versão** do bundle e **Autor: Blend Tecnologia**, que abrem https://blendtecnologia.com.br),
**Abrir no login** e **Sair**. Os textos ficam em `Sources/IPv6Core/UIText.swift`.
O estado é relido a cada 30 s e ao acordar do repouso.

## Como funciona

* **Leitura** (sem privilégios): `networksetup -listnetworkserviceorder` (nome, porta e dispositivo),
  `-listallnetworkservices` (asterisco = desabilitado) e `-getinfo <serviço>` (linha `IPv6: Automatic|Off|Manual|Link-local`).
  Se o `getinfo` não trouxer a linha `IPv6:` (num Mac real com macOS 27, o Wi-Fi em **Somente link-local** não a imprime),
  o método é lido do conjunto de rede atual pelo framework SystemConfiguration (`ConfigMethod` do IPv6), também sem privilégios.
* **Quais serviços**: habilitados e físicos (dispositivo `enN`). **Ignorados**: serviços desabilitados (`*`),
  VPNs (FortiClient, L2TP, etc. — sem `enN`), bridges (`bridge0`) e serviços com IPv6 **Manual** (nunca alterados, só listados como "não alterado").
  Serviços habilitados mas desconectados entram também (assim o IPv6 fica desligado ao plugar o cabo depois).
* **Desligar**: `networksetup -setv6off <serviço>` em cada serviço gerenciado em Automatic; antes, grava o método original
  em `~/Library/Application Support/IPv6Toggle/original-methods.json`. Serviço em **Somente link-local** já conta como
  desligado e fica como está.
* **Ligar**: `-setv6automatic` em todo serviço gerenciado em Off ou Somente link-local. Ligar significa ter IPv6 de
  internet: o app **nunca** volta um serviço para link-local. Os registros guardados são descartados.
* **Estado "desligado"** = todos os serviços gerenciados sem IPv6 de internet (Off ou Somente link-local). Na lista
  "Suas redes", link-local aparece como "Desligado (somente rede local)". Alternar a partir de qualquer outro estado desliga.

### Privilégios (caminho simples e seguro)

Alterar o IPv6 pede administrador. O app faz **uma única chamada** para todos os serviços:

```
/usr/bin/osascript -e 'on run argv' \
  -e 'do shell script (item 1 of argv) with prompt (item 2 of argv) with administrator privileges' \
  -e 'end run' "<script>" "<mensagem>"
```
* O AppleScript é **constante**; o script de shell vai como **argumento do processo** (`argv`), nunca interpolado no código AppleScript.
* O app executa o `osascript` direto com `Process` (sem shell no meio).
* O script é `x=0; /usr/sbin/networksetup -setv6off 'Nome' || x=1; …; exit $x`: caminho absoluto,
  cada nome de serviço entre aspas simples POSIX (`'` → `'\''`), nomes com caracteres de controle/quebra de linha são **recusados**.
  Há teste que passa nomes hostis (`$(…)`, crases, aspas, `;`) por um `/bin/sh` real e confirma que voltam idênticos.
* Se você cancelar o diálogo, nada muda (o app trata o erro `-128`).

**Limitação:** pede a senha de administrador **a cada alternância** (não há cache). Touch ID não é oferecido por esse diálogo.

### Trabalho futuro (não implementado)
Helper privilegiado instalado via **`SMAppService.daemon`** (LaunchDaemon empacotado em
`Contents/Library/LaunchDaemons`, comunicação por XPC, validando a assinatura do cliente). Autorizaria uma vez e
dispensaria a senha a cada clique, mas exige assinatura com Developer ID, aprovação do usuário em Ajustes do
Sistema > Itens de Login e um serviço XPC cuidadosamente restrito às ações `setv6off/automatic/LinkLocal`.

## Compilar no Mac

Requisitos: macOS 13+, Xcode 15+ ou Command Line Tools (`xcode-select --install`).

```bash
cd macos
swift test                    # 47 testes da lógica (também roda no Linux)
./build.sh                    # → dist/IPv6Toggle.app e dist/IPv6Toggle-1.0.0-macos-universal.zip (arm64+x86_64, assinatura ad-hoc)
ARCHS=arm64 ./build.sh        # mais rápido, só Apple Silicon (→ IPv6Toggle-1.0.0-macos-arm64.zip)
open dist/IPv6Toggle.app
```
(Na raiz do monorepo: `make macos-test`, `make macos-app`.) Também dá para abrir a pasta `macos/` no Xcode
(File > Open… escolhendo o `Package.swift`) e rodar o esquema `IPv6Toggle` — mas só o `build.sh` gera o `.app` com `Info.plist`/`LSUIElement`.

O `build.sh` roda `swift build -c release`, monta `IPv6Toggle.app` (Info.plist a partir de `Resources/Info.plist`,
versão do arquivo `VERSION`), assina com `codesign -s -` (ad-hoc) e gera o zip com `ditto`.

## Para os amigos: instalar o zip (app não notarizado)

1. Baixe [`IPv6Toggle-1.0.0-macos-universal.zip`](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.0.0-macos-universal.zip)
   da [última release](https://github.com/blendtecnologia/ipv6-toggle/releases/latest), descompacte e arraste `IPv6Toggle.app` para `/Applications`.
2. Como o app **não é notarizado**, o Gatekeeper vai bloquear na primeira vez. Escolha **um** destes:
   * **Botão direito no app > Abrir > Abrir** (confirme o aviso); ou
   * Ajustes do Sistema > Privacidade e Segurança > "Abrir mesmo assim" (aparece após a primeira tentativa); ou
   * no Terminal: `xattr -dr com.apple.quarantine /Applications/IPv6Toggle.app`
3. O ícone aparece na barra de menus. Ative **Abrir no login** no menu se quiser (o app precisa estar em `/Applications`).
4. Desinstalar: religue o IPv6 pelo menu, saia do app, apague `IPv6Toggle.app` e `~/Library/Application Support/IPv6Toggle`.

## Notarização (Developer ID)

Para distribuir sem avisos (conta Apple Developer paga):

```bash
xcrun notarytool store-credentials "ipv6toggle-notary" \
  --apple-id SEU@ID --team-id TEAMID --password SENHA_ESPECIFICA_DE_APP
SIGN_IDENTITY="Developer ID Application: Samuel Edson (TEAMID)" \
NOTARY_PROFILE=ipv6toggle-notary NOTARIZE=1 ./build.sh
```
`notarize.sh` envia o zip (`notarytool submit --wait`), grampeia o ticket (`stapler staple`), refaz o zip e roda `spctl --assess`.
Com Developer ID o build usa `--options runtime --timestamp` (hardened runtime). **Não testado.**
O app não usa App Sandbox (precisa chamar `networksetup`/`osascript`), então não serve para a Mac App Store.

## Estrutura

```
macos/
├── Package.swift            IPv6Core (lib) + IPv6Toggle (app) + IPv6CoreTests
├── Sources/IPv6Core/        Models, Parsing (funções puras), Planning (plano + escape), Runner, OriginalStore, Controller
├── Sources/IPv6Toggle/      App.swift (AppKit: NSStatusItem, NSMenu, NSSwitch; no Linux compila só um stub)
├── Tests/IPv6CoreTests/     XCTest com saídas de exemplo e runner falso
├── Resources/Info.plist     bundle id, LSUIElement, macOS 13+
├── build.sh · notarize.sh · Makefile · VERSION
```

## Limitações conhecidas
* Senha de administrador a cada clique (veja "Trabalho futuro").
* Só atua em serviços físicos `enN`; VPN do próprio macOS e `bridge0` não são tocados. Em túnel completo só IPv4,
  desligar o IPv6 nos serviços físicos impede vazamento fora da VPN — mas não afeta o IPv6 dentro do túnel.
* Serviço criado depois (novo adaptador USB) só é coberto no próximo clique/atualização.
* Sem ícone próprio do app (só aparece na barra de menus, com símbolos SF).
* Se você mudar o IPv6 por fora (Ajustes do Sistema), o app só percebe na próxima atualização (até 30 s).
