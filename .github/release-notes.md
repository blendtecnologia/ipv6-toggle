Liga e desliga o **IPv6** com um clique e mostra o estado atual: extensão do GNOME no Linux, app de barra de menus no macOS e app da área de notificação no Windows.

## Novidades

@NOVIDADES@

## Downloads

| Plataforma | Arquivo |
|---|---|
| Linux (GNOME 45–50) | `IPv6Toggle-@VERSION@-linux-gnome-extension.zip` |
| Linux, auxiliar de kernel opcional (sudo) | `IPv6Toggle-@VERSION@-linux-kernel-helper.tar.gz` |
| macOS 13+ (Apple Silicon e Intel) | `IPv6Toggle-@VERSION@-macos-universal.zip` |
| Windows 10/11 x64 | `IPv6Toggle-@VERSION@-windows-x64.zip` |

Confira os arquivos com `sha256sum -c SHA256SUMS.txt` (no macOS: `shasum -a 256 -c SHA256SUMS.txt`).

## Instalação rápida

- **Linux:** `gnome-extensions install --force IPv6Toggle-@VERSION@-linux-gnome-extension.zip`, saia e entre de novo na sessão e rode `gnome-extensions enable ipv6-toggle@blendtecnologia.com.br`. No Ubuntu, se o ícone não aparecer: `gsettings set org.gnome.shell disable-user-extensions false`.
- **macOS:** descompacte, mova `IPv6Toggle.app` para Aplicativos e, como o app tem assinatura ad-hoc (não notarizado), abra na primeira vez com botão direito → Abrir (ou `xattr -dr com.apple.quarantine /Applications/IPv6Toggle.app`).
- **Windows:** extraia o zip e rode `IPv6Toggle.exe`. O exe não é assinado: no aviso do SmartScreen, clique em "Mais informações" → "Executar assim mesmo". Cada alternância pede confirmação do UAC.

Instruções completas no [README](https://github.com/blendtecnologia/ipv6-toggle#readme).

## Status dos testes

- **Linux:** usado e testado no Ubuntu 26.04 (GNOME 50, Wayland).
- **macOS:** usado e testado num Mac com macOS 27 (Apple Silicon); também compila e passa nos testes no CI.
- **Windows:** compila, passa nos testes automatizados e o exe inicia no CI (Windows do GitHub), mas **ainda não foi usado num PC de verdade** (bandeja e UAC não testados).

Licença GPL-2.0-or-later · © 2026 Samuel Edson / Blend Tecnologia
