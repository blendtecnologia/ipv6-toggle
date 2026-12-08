# IPv6 Toggle

Liga e desliga o **IPv6** com um clique na barra superior/de menus e mostra o estado atual.
Útil, por exemplo, para evitar vazamento de IPv6 fora de uma VPN em túnel completo só IPv4
(FortiClient e similares).

| Plataforma | Pasta | O que é | Autenticação | Leia |
|---|---|---|---|---|
| **Linux (GNOME 45–50)** | [`linux/`](linux/) | Extensão GNOME Shell (GJS) + backend em bash/`nmcli` | Nenhuma no modo NM (sem sudo); auxiliar de kernel opcional com sudo uma vez | [linux/README.md](linux/README.md) |
| **macOS 13+** | [`macos/`](macos/) | App de barra de menus em Swift/SwiftUI (`MenuBarExtra`) | Senha de administrador a cada alternância | [macos/README.md](macos/README.md) |

Estado de cada versão:
* **Linux** — usada e confirmada no Ubuntu 26.04 (GNOME Shell 50, Wayland), com FortiClient conectado.
* **macOS** — **ainda não foi compilada nem executada num Mac**. A lógica (parse do `networksetup`,
  plano de mudanças, escape de comandos, estado salvo) compila e passa em 26 testes no Linux; a interface
  SwiftUI e o `build.sh` foram escritos com cuidado, mas não testados. Veja os detalhes no README do macOS.

## Estrutura

```
.
├── linux/          extensão GNOME, scripts, auxiliar de kernel, testes, Makefile
├── macos/          Swift Package (IPv6Core + app IPv6Toggle), build.sh, testes XCTest
├── .github/workflows/   CI (macos.yml, linux.yml) — só valem se publicado no GitHub
├── .gitlab-ci.yml  equivalente para GitLab, comentado
├── Makefile        delega: make linux-<alvo> / macos-<alvo>, test, lint, pack
├── CHANGELOG.md
└── LICENSE         GPL-2.0-or-later
```

## Atalhos (raiz)

```bash
make lint            # linux + macos (plist, shellcheck)
make test            # testes do Linux (+ macOS se houver `swift` instalado)
make pack            # zip da extensão GNOME → linux/dist/
make linux-install   # = make -C linux install
make macos-app       # = make -C macos app  (só no Mac)
```

## Publicação

Ainda sem remoto: este repositório é apenas local. O que falta para publicar está descrito em
[PUBLICAR.md](PUBLICAR.md).

## Licença

GPL-2.0-or-later — © 2026 Samuel Silva / Blend Tecnologia. Veja [LICENSE](LICENSE).
