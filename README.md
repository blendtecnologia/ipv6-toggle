# IPv6 Toggle

[![linux](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/linux.yml/badge.svg)](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/linux.yml)
[![macos](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/macos.yml/badge.svg)](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/macos.yml)
[![Windows](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/windows.yml/badge.svg)](https://github.com/blendtecnologia/ipv6-toggle/actions/workflows/windows.yml)
[![release](https://img.shields.io/github/v/release/blendtecnologia/ipv6-toggle?label=release)](https://github.com/blendtecnologia/ipv6-toggle/releases/latest)

Liga e desliga o **IPv6** com **um clique** e mostra o estado atual, direto na barra do sistema:
na barra superior do GNOME (Linux), na barra de menus (macOS) ou na área de notificação, perto do relógio (Windows).

Para que serve: muitas VPNs corporativas em túnel completo (FortiClient e similares) só cuidam do IPv4.
Com o IPv6 ligado no Wi-Fi ou no cabo, o tráfego IPv6 pode sair **por fora** da VPN. Desligar o IPv6 nas
interfaces físicas fecha esse vazamento sem derrubar a VPN, e um clique liga tudo de novo.

![Ícone nos quatro estados: verde, cinza com risco, âmbar e "?"](docs/icone-estados.png)

| Ícone "IP / v6" | Estado |
|---|---|
| **verde** | IPv6 ligado |
| **cinza com risco vermelho** | IPv6 desligado |
| **âmbar** | parcial: ligado em algumas interfaces e desligado em outras |
| **cinza claro com "?"** | não foi possível ler o estado |

O mesmo ícone, sem texto ao lado, aparece nas três plataformas: barra superior do GNOME, barra de menus do macOS
e área de notificação do Windows.

## Download

Página da última versão: **https://github.com/blendtecnologia/ipv6-toggle/releases/latest**

| Plataforma | Arquivo (versão 1.0.0) |
|---|---|
| **Linux** (GNOME 45–50) | [IPv6Toggle-1.0.0-linux-gnome-extension.zip](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.0.0-linux-gnome-extension.zip) |
| Linux, auxiliar de kernel opcional | [IPv6Toggle-1.0.0-linux-kernel-helper.tar.gz](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.0.0-linux-kernel-helper.tar.gz) |
| **macOS** 13+ (Apple Silicon e Intel) | [IPv6Toggle-1.0.0-macos-universal.zip](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.0.0-macos-universal.zip) |
| **Windows** 10/11 (x64) | [IPv6Toggle-1.0.0-windows-x64.zip](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.0.0-windows-x64.zip) |
| Hashes SHA-256 | [SHA256SUMS.txt](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/SHA256SUMS.txt) |

Os links acima apontam para a release mais recente, e o nome de cada arquivo inclui a versão. Numa versão
nova, use a [página de releases](https://github.com/blendtecnologia/ipv6-toggle/releases/latest).

Para conferir o download: `sha256sum -c --ignore-missing SHA256SUMS.txt` (Linux),
`shasum -a 256 -c SHA256SUMS.txt` (macOS; avisa dos arquivos que você não baixou) ou
`Get-FileHash .\IPv6Toggle-1.0.0-windows-x64.zip` (Windows, compare com a linha do arquivo).

## Instalação rápida

### Linux (GNOME)

```bash
gnome-extensions install --force IPv6Toggle-1.0.0-linux-gnome-extension.zip
gnome-session-quit --logout          # no Wayland, a extensão nova só aparece após sair e entrar de novo
# depois de entrar de novo:
gnome-extensions enable ipv6-toggle@blendtecnologia.com.br
```

O Ubuntu às vezes bloqueia todas as extensões instaladas pelo usuário. Se o ícone não aparecer:

```bash
gsettings get org.gnome.shell disable-user-extensions     # se responder true:
gsettings set org.gnome.shell disable-user-extensions false
```

Sem sudo, a extensão desliga o IPv6 nas conexões do NetworkManager. O **auxiliar de kernel** é opcional e
desliga o IPv6 no sistema inteiro, incluindo o túnel de VPNs de terceiros e o Docker. Ele pede sudo uma vez:

```bash
tar -xzf IPv6Toggle-1.0.0-linux-kernel-helper.tar.gz
cd ipv6-toggle-helper-1.0.0 && ./install-helper.sh
```

Detalhes, desinstalação e modos: [linux/README.md](linux/README.md).

### macOS

1. Descompacte o zip e arraste **IPv6Toggle.app** para **Aplicativos**.
2. O app não é notarizado pela Apple, então o Gatekeeper bloqueia a primeira abertura. Use **botão direito → Abrir → Abrir**
   ou, no Terminal:
   ```bash
   xattr -dr com.apple.quarantine /Applications/IPv6Toggle.app
   ```
3. O ícone aparece na barra de menus. Cada alternância pede a senha de administrador.

Detalhes: [macos/README.md](macos/README.md).

### Windows

1. Extraia o zip numa pasta fixa, por exemplo `%LOCALAPPDATA%\Programs\IPv6Toggle\`, e rode **IPv6Toggle.exe**.
2. O exe não é assinado, então o **SmartScreen** pode avisar "O Windows protegeu seu computador". Clique em
   **Mais informações → Executar assim mesmo**.
3. O ícone **IP / v6** aparece na área de notificação. Se não estiver visível, procure na seta `^`. Cada alternância pede confirmação do **UAC**.

Detalhes: [windows/README.md](windows/README.md).

## Status dos testes

| Plataforma | Pasta | Feito em | Testado |
|---|---|---|---|
| **Linux** (GNOME 45–50) | [`linux/`](linux/) | extensão GNOME Shell (GJS) + `nmcli` | ✅ **usado de verdade** no Ubuntu 26.04 (GNOME 50, Wayland) com a VPN FortiClient conectada; 24 testes do backend + 14 da interface + lint no CI |
| **macOS** 13+ | [`macos/`](macos/) | Swift/AppKit (`NSStatusItem` + `NSMenu`) + `networksetup` | ⚠️ compila e passa em 47 testes no CI e num Mac real (macOS 27), onde o app abre e lê a rede; **interruptor com a senha de administrador ainda a conferir** |
| **Windows** 10/11 | [`windows/`](windows/) | C# .NET 8 / WinForms + `Disable-NetAdapterBinding` | ⚠️ **só no CI**: compila, passa em 98 testes e o exe inicia e lê os adaptadores no Windows do GitHub; **ainda não foi usado num PC** (bandeja e UAC não testados) |

Se testar no Mac ou no Windows, abra uma [issue](https://github.com/blendtecnologia/ipv6-toggle/issues) contando como foi.

## Para desenvolvedores

```
.
├── linux/          extensão GNOME, scripts, auxiliar de kernel, testes, Makefile
├── macos/          Swift Package (IPv6Core + app IPv6Toggle), build.sh, testes XCTest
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
make lint            # linux + macos (shellcheck, metadata, plist)
make test            # Linux (+ macOS se houver `swift`, + Windows se houver `dotnet`)
make pack            # zip da extensão GNOME → linux/dist/
make linux-install   # = make -C linux install
make macos-app       # = make -C macos app  (só no Mac)
make windows-test    # = make -C windows test (xUnit; precisa do .NET 8 SDK)
make windows-zip     # = make -C windows zip  → windows/artifacts/IPv6Toggle-1.0.0-windows-x64.zip
```

As releases são geradas pelo workflow `release.yml` ao enviar uma tag `v*`. Veja [PUBLICAR.md](PUBLICAR.md).
Histórico: [CHANGELOG.md](CHANGELOG.md).

## Licença

GPL-2.0-or-later. © 2026 Samuel Edson / Blend Tecnologia. Veja [LICENSE](LICENSE).
