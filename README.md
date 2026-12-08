# IPv6 Toggle

[![linux](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/linux.yml/badge.svg)](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/linux.yml)
[![macos](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/macos.yml/badge.svg)](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/macos.yml)
[![Windows](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/windows.yml/badge.svg)](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/windows.yml)
[![release](https://img.shields.io/github/v/release/blendtecnologia/ipv6-toggle?label=release)](https://github.com/blendtecnologia/ipv6-toggle/releases/latest)

Liga e desliga o **IPv6** do computador com **um clique** e mostra o estado atual, direto na barra do sistema:
na barra superior do GNOME (Linux), na barra de menus (macOS) ou na área de notificação, perto do relógio (Windows).
Sem abrir configurações de rede e sem decorar comandos.

![Ícone nos quatro estados: verde, cinza com risco, âmbar e "?"](docs/icone-estados.png)

| Ícone "IP / v6" | Estado |
|---|---|
| **verde** | IPv6 ligado |
| **cinza com risco vermelho** | IPv6 desligado |
| **âmbar** | parcial: ligado em algumas redes e desligado em outras |
| **cinza claro com "?"** | não foi possível ler o estado |

O mesmo ícone, sem texto ao lado, aparece nas três plataformas.

## O que tem no menu

- **IPv6** com um interruptor e uma linha dizendo o estado: "Ligado: sua conexão usa IPv4 e IPv6" ou
  "Desligado: sua conexão usa só IPv4". No Mac, o interruptor fica à direita, como no menu de Wi-Fi.
- **Suas redes**: cada rede (Wi-Fi, cabo, adaptador USB...) com o estado dela, por exemplo `Wi-Fi: Ligado`.
- **Detalhes técnicos**: os valores crus de cada sistema, **Atualizar** e, no fim, **Versão** e
  **Autor: Blend Tecnologia** (abrem https://blendtecnologia.com.br).

Uma rede em **"Somente link-local"** (só endereço que começa com `fe80`) não tem IPv6 de internet. Por isso ela conta
como **desligada** e aparece como "Desligado (somente rede local)". Ao ligar, o app a coloca em automático.

## Download

Página da última versão: **https://github.com/blendtecnologia/ipv6-toggle/releases/latest**

| Plataforma | Arquivo (versão 1.1.0) |
|---|---|
| **Linux** (GNOME 45–50) | [IPv6Toggle-1.1.0-linux-gnome-extension.zip](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.1.0-linux-gnome-extension.zip) |
| Linux, auxiliar de kernel opcional | [IPv6Toggle-1.1.0-linux-kernel-helper.tar.gz](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.1.0-linux-kernel-helper.tar.gz) |
| **macOS** 13+ (Apple Silicon e Intel) | [IPv6Toggle-1.1.0-macos-universal.zip](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.1.0-macos-universal.zip) |
| **Windows** 10/11 (x64) | [IPv6Toggle-1.1.0-windows-x64.zip](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.1.0-windows-x64.zip) |
| Hashes SHA-256 | [SHA256SUMS.txt](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/SHA256SUMS.txt) |

Os links acima apontam para a release mais recente, e o nome de cada arquivo inclui a versão. Numa versão
nova, use a [página de releases](https://github.com/blendtecnologia/ipv6-toggle/releases/latest).

Para conferir o download: `sha256sum -c --ignore-missing SHA256SUMS.txt` (Linux),
`shasum -a 256 -c SHA256SUMS.txt` (macOS; avisa dos arquivos que você não baixou) ou
`Get-FileHash .\IPv6Toggle-1.1.0-windows-x64.zip` (Windows, compare com a linha do arquivo).

## Instalação rápida

### Linux (GNOME)

```bash
gnome-extensions install --force IPv6Toggle-1.1.0-linux-gnome-extension.zip
gnome-session-quit --logout          # no Wayland, a extensão nova só aparece após sair e entrar de novo
# depois de entrar de novo:
gnome-extensions enable ipv6-toggle@blendtecnologia.com.br
```

O Ubuntu às vezes bloqueia todas as extensões instaladas pelo usuário. Se o ícone não aparecer:

```bash
gsettings get org.gnome.shell disable-user-extensions     # se responder true:
gsettings set org.gnome.shell disable-user-extensions false
```

Clique esquerdo no ícone liga/desliga; clique direito abre o menu. Sem sudo, a extensão muda o IPv6 das conexões
do NetworkManager. O **auxiliar de kernel** é opcional e desliga o IPv6 no sistema inteiro, incluindo interfaces
fora do NetworkManager e o Docker. Ele pede sudo uma vez:

```bash
tar -xzf IPv6Toggle-1.1.0-linux-kernel-helper.tar.gz
cd ipv6-toggle-helper-1.1.0 && ./install-helper.sh
```

Detalhes, desinstalação e modos: [linux/README.md](linux/README.md).

### macOS

1. Descompacte o zip e arraste **IPv6Toggle.app** para **Aplicativos**.
2. Na primeira vez, abra com **botão direito → Abrir → Abrir** (veja "Dúvidas comuns").
3. O ícone aparece na barra de menus. Clique nele e use o interruptor **IPv6**. Cada mudança pede a senha de
   administrador; se você cancelar, nada muda e o interruptor volta para onde estava.

Detalhes: [macos/README.md](macos/README.md).

### Windows

1. Extraia o zip numa pasta fixa, por exemplo `%LOCALAPPDATA%\Programs\IPv6Toggle\`, e rode **IPv6Toggle.exe**.
2. O exe não é assinado, então o **SmartScreen** pode avisar "O Windows protegeu seu computador". Clique em
   **Mais informações → Executar assim mesmo**.
3. O ícone **IP / v6** aparece na área de notificação. Se não estiver visível, procure na seta `^`. Clique esquerdo
   liga/desliga, clique direito abre o menu. Cada mudança pede confirmação do **UAC**.

Detalhes: [windows/README.md](windows/README.md).

## Dúvidas comuns

**No Mac, aparece "não é possível abrir" ou "desenvolvedor não identificado".**
O app tem assinatura *ad-hoc* (não é notarizado pela Apple). Na primeira vez, clique com o **botão direito** no
IPv6Toggle.app → **Abrir** → **Abrir**. Depois disso ele abre normalmente. Também funciona no Terminal:
`xattr -dr com.apple.quarantine /Applications/IPv6Toggle.app`.

**Como confiro se o IPv6 está ligado de verdade?**
- Abra https://test-ipv6.com no navegador: ele diz se você tem IPv6 funcionando.
- No Terminal: `ifconfig` (macOS) ou `ip -6 addr` (Linux); no Windows, `ipconfig`.
- Procure endereços IPv6 que começam com **2** (por exemplo `2804:…`): esses são de internet. Se só houver
  endereços que começam com `fe80`, o IPv6 está só na rede local, e o app mostra a rede como desligada.

## Status dos testes

| Plataforma | Pasta | Feito em | Testado |
|---|---|---|---|
| **Linux** (GNOME 45–50) | [`linux/`](linux/) | extensão GNOME Shell (GJS) + `nmcli` | ✅ **usado de verdade** no Ubuntu 26.04 (GNOME 50, Wayland); 24 testes do backend + 14 da interface + lint no CI |
| **macOS** 13+ | [`macos/`](macos/) | Swift/AppKit (`NSStatusItem` + `NSMenu`) + `networksetup` | ✅ **usado de verdade** num Mac com macOS 27 (Apple Silicon); 47 testes no CI e no Mac |
| **Windows** 10/11 | [`windows/`](windows/) | C# .NET 8 / WinForms + `Disable-NetAdapterBinding` | ⚠️ **só no CI**: compila, passa em 98 testes e o exe inicia e lê os adaptadores no Windows do GitHub; **ainda não foi usado num PC** (bandeja e UAC não testados) |

Se testar no Windows, abra uma [issue](https://github.com/blendtecnologia/ipv6-toggle/issues) contando como foi.

## Para desenvolvedores

```
.
├── linux/          extensão GNOME, scripts, auxiliar de kernel, testes, Makefile
├── macos/          Swift Package (IPv6Core + app IPv6Toggle em AppKit), build.sh, testes XCTest
├── windows/        solução .NET 8 (IPv6Toggle.Core + app WinForms), build.ps1, Makefile, testes xUnit
├── tools/icon/     desenho único do ícone "IP / v6" (make_icons.py gera os SVGs do Linux e a geometria Swift/C#)
├── docs/           imagem dos estados do ícone
├── .github/workflows/   CI por plataforma (linux.yml, macos.yml, windows.yml) e release.yml (pacotes + release)
├── .gitlab-ci.yml  equivalente para GitLab, comentado
├── Makefile        delega: make linux-<alvo> / macos-<alvo> / windows-<alvo>, test, lint, pack
├── CHANGELOG.md · PUBLICAR.md (como lançar uma versão)
└── LICENSE         GPL-2.0-or-later
```

```bash
make lint            # linux + macos (shellcheck, metadata, plist) e versões iguais nas três plataformas
make test            # Linux (+ macOS se houver `swift`, + Windows se houver `dotnet`)
make pack            # zip da extensão GNOME → linux/dist/
make linux-install   # = make -C linux install
make macos-app       # = make -C macos app  (só no Mac)
make windows-test    # = make -C windows test (xUnit; precisa do .NET 8 SDK)
make windows-zip     # = make -C windows zip  → windows/artifacts/IPv6Toggle-1.1.0-windows-x64.zip
```

As releases são geradas pelo workflow `release.yml` ao enviar uma tag `v*`. Veja [PUBLICAR.md](PUBLICAR.md).
Histórico: [CHANGELOG.md](CHANGELOG.md).

## Licença

GPL-2.0-or-later. © 2026 Samuel Edson / Blend Tecnologia. Veja [LICENSE](LICENSE).
