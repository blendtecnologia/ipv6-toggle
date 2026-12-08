# IPv6 Toggle — Linux (GNOME)

> Parte do monorepo [IPv6 Toggle](../README.md). Versões macOS e Windows: [../macos/README.md](../macos/README.md), [../windows/README.md](../windows/README.md).
> Os comandos abaixo assumem que você está dentro de `linux/`.

Extensão GNOME Shell que põe o ícone **IP / v6** na barra superior para **ligar/desligar o IPv6 com um clique**
e mostra o estado atual. UUID: `ipv6-toggle@blendtecnologia.com.br` · GNOME Shell 45–50 ·
Licença GPL-2.0-or-later · © 2026 Samuel Edson / Blend Tecnologia.

![Ícone nos quatro estados](../docs/icone-estados.png)

| Ícone (só o ícone, sem texto) | Significado |
|---|---|
| verde | IPv6 ligado nas interfaces de saída |
| cinza com risco vermelho | IPv6 desligado |
| âmbar | parcial/inconsistente (ex.: NM diz `auto`, kernel com `disable_ipv6=1`) |
| cinza claro com "?" | não foi possível ler o estado |

Os SVGs ficam em `ipv6-toggle@blendtecnologia.com.br/icons/` e são gerados por `../tools/icon/make_icons.py`
(o texto já vem em contornos, então não depende de fonte instalada).

* **Clique esquerdo**: alterna (ligado → desligado; desligado → ligado; parcial → desligado).
* **Clique direito**: abre o menu, em português simples:
  * chave **IPv6** e uma linha explicando o estado ("Ligado: sua conexão usa IPv4 e IPv6",
    "Desligado: só IPv4. Útil com VPN para evitar vazamentos" ou "Parcial: desligado em algumas redes");
  * **Suas redes**: cada rede com ícone e estado, por exemplo `Wi-Fi · MinhaRede: Desligado`,
    `Cabo de rede: Ligado` e `Túnel da VPN (fctvpn0): Desligado`;
  * **Detalhes técnicos** (fechado): valores crus (modo, `method`, kernel), **Abrir log**, **Atualizar** e, no fim, **Versão: 1.0.0** e
    **Autor: Blend Tecnologia** (lidos do `metadata.json`: `version-name`, `author`; clicar abre `author-url`,
    https://blendtecnologia.com.br). O campo `url` continua sendo a página do projeto no GitHub.
* Avisos e erros aparecem como notificação em português claro; os detalhes do erro ficam em "Detalhes técnicos".

---

## Para os amigos: instalar o zip

Baixe da [última release](https://github.com/blendtecnologia/ipv6-toggle/releases/latest):
[`IPv6Toggle-1.0.0-linux-gnome-extension.zip`](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.0.0-linux-gnome-extension.zip)
e, se quiser o auxiliar de kernel,
[`IPv6Toggle-1.0.0-linux-kernel-helper.tar.gz`](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.0.0-linux-kernel-helper.tar.gz).
O zip da release é o mesmo `ipv6-toggle@blendtecnologia.com.br.shell-extension.zip` gerado por `make pack`, só renomeado.

Pré-requisitos: Ubuntu/Fedora com GNOME 45–50 e NetworkManager.
Testado em Ubuntu 26.04 (GNOME Shell 50, Wayland): o modo NM, sem o auxiliar, desliga o IPv6 e a VPN FortiClient em túnel completo continua conectada.

1. **Instale o zip** (sem sudo):
   ```bash
   gnome-extensions install --force IPv6Toggle-1.0.0-linux-gnome-extension.zip
   ```
2. **Saia da sessão e entre de novo** (no Wayland o GNOME só enxerga extensões novas após novo login):
   ```bash
   gnome-session-quit --logout
   ```
3. **Habilite**:
   ```bash
   gnome-extensions enable ipv6-toggle@blendtecnologia.com.br
   gnome-extensions info ipv6-toggle@blendtecnologia.com.br   # deve dizer Habilitada / ACTIVE
   ```
4. **Se o Ubuntu bloquear extensões do usuário** (o ícone não aparece e `info` diz desabilitada):
   ```bash
   gsettings get org.gnome.shell disable-user-extensions     # se "true":
   gsettings set org.gnome.shell disable-user-extensions false
   ```
   (Ou ative "Extensões" no app *Gerenciador de Extensões*.)
5. **Opcional — auxiliar de kernel (modo híbrido, pede sudo uma vez)**: use o tar.gz da release
   (é o `ipv6-toggle-helper-1.0.0.tar.gz` gerado por `make pack-helper`) ou a pasta `helper/` deste repositório:
   ```bash
   tar -xzf IPv6Toggle-1.0.0-linux-kernel-helper.tar.gz
   cd ipv6-toggle-helper-1.0.0 && ./install-helper.sh
   # ou, a partir do repositório: ./helper/install-helper.sh
   ```
6. **Desinstalar**:
   ```bash
   # religue o IPv6 e devolva o ipv6.method original das conexões
   bash ~/.local/share/gnome-shell/extensions/ipv6-toggle@blendtecnologia.com.br/bin/ipv6-toggle restore-all
   gnome-extensions uninstall ipv6-toggle@blendtecnologia.com.br
   rm -rf ~/.config/ipv6-toggle ~/.local/state/ipv6-toggle
   ./helper/uninstall-helper.sh     # só se instalou o auxiliar (pede sudo); na pasta do tar.gz: ./uninstall-helper.sh
   ```

### Modo NM × modo híbrido

| | **NM** (padrão sem auxiliar) | **Híbrido** (com auxiliar instalado) |
|---|---|---|
| Precisa de sudo? | não | só uma vez, para instalar o auxiliar |
| O que desliga | `ipv6.method=disabled` nas conexões de saída do NetworkManager (Wi-Fi, cabo, celular, Bluetooth, VPNs do NM, WireGuard) | o mesmo **e** `net.ipv6.conf.all/default.disable_ipv6=1` no kernel |
| Alcança | só interfaces gerenciadas pelo NM | todas: túnel de VPN de terceiros (FortiClient etc.), Docker, libvirt, loopback, interfaces criadas depois |
| VPN em túnel completo só IPv4 | evita vazamento (sem IPv6 na saída física, nada sai fora do túnel) | idem, e também sem IPv6 dentro do túnel |
| Desfaz `sudo sysctl -w ...disable_ipv6=1` manual? | não (precisa root) | sim |
| Muda perfis do NM? | sim; o método original fica salvo e é restaurado | sim, idem |

O modo é escolhido em `~/.config/ipv6-toggle/config` (uma linha, só lida, nunca executada):
`BACKEND=auto` (padrão: híbrido se o auxiliar existir, senão NM), `nm` ou `sysctl` (só kernel).

---

## Instalar a partir do repositório

```bash
cd linux            # (a partir da raiz do monorepo; ou: make linux-install na raiz)
make install        # gera dist/*.zip e instala com ./install.sh --zip (sem sudo)
# ou: ./install.sh  # copia direto da pasta
```
O `install.sh` não mexe na rede. Ele:
1. instala em `~/.local/share/gnome-shell/extensions/ipv6-toggle@blendtecnologia.com.br`;
2. migra o UUID antigo `ipv6-toggle@movida.local`, se existir (restaura o que ele mudou e remove);
3. cria `~/.config/ipv6-toggle/config` com `BACKEND=auto`;
4. se `disable-user-extensions` for `true`, muda para `false` e guarda o valor antigo para o uninstall;
5. salva um snapshot do estado de rede em `~/.local/state/ipv6-toggle/snapshot-antes-da-instalacao.txt`;
6. habilita a extensão (`enabled-extensions`). No Wayland, faça logout/login.

Desinstalar: `make uninstall` (ou `./uninstall.sh`; `--keep-user-extensions` mantém o
`disable-user-extensions` como está — útil ao trocar de versão). Auxiliar: `./helper/uninstall-helper.sh`.

## Desenvolvimento

| Alvo | O que faz |
|---|---|
| `make pack` | `dist/ipv6-toggle@blendtecnologia.com.br.shell-extension.zip` (mesma estrutura do `gnome-extensions pack`) |
| `make pack-helper` | `dist/ipv6-toggle-helper-<versão>.tar.gz` (auxiliar fica **fora** do zip) |
| `make install` / `make uninstall` | instala/remove para o usuário atual |
| `make test` | testes do backend com `nmcli` e `/proc` falsos + conferência do zip |
| `make lint` | shellcheck, metadata.json, SVG/polkit XML, sintaxe do extension.js (gjs ou node) |

`dist/` é só saída reconstruível (ignorada no git). Na raiz do monorepo: `make linux-pack`, `make linux-test`, etc.
Histórico de versões: [../CHANGELOG.md](../CHANGELOG.md).

## Como funciona

`extension.js` desenha o ícone e chama `bin/ipv6-toggle` (bash + `nmcli`, como usuário comum).

* **Desligar**: guarda o `ipv6.method` de cada conexão de saída ativa, muda para `disabled` e faz
  `nmcli device reapply` (aplica sem derrubar o Wi-Fi — a VPN não cai). No híbrido, antes chama
  `pkexec /usr/local/libexec/ipv6-toggle-helper disable`.
* **Ligar**: (híbrido: `helper enable`) e restaura o método original + `reapply`. Conexões em `ipv6.method=link-local`
  (só endereço fe80, sem IPv6 de internet) contam como **desligadas** ("Desligado (somente rede local)"): desligar não
  mexe nelas e ligar as põe em `auto`; um original `link-local` também volta como `auto`.
* **Vigia**: enquanto desligado, ao trocar de rede ou se `all`/`default` voltarem a 0, reaplica.
* **Não mexe** em loopback, bridges do Docker/libvirt nem conexões com IPv6 manual/compartilhado (avisa).
* **Estado** = kernel (`/proc/sys/net/ipv6/conf/<if>/disable_ipv6`) das interfaces de saída e túneis.
* Sem senha no NM porque a regra polkit do Ubuntu libera `settings.modify.system` para o grupo `sudo`
  em sessão local ativa. Em outras distros pode pedir senha.
* Log: `~/.local/state/ipv6-toggle/log`. Manual: `bash .../bin/ipv6-toggle status`.

### Auxiliar de kernel — segurança

* `/usr/local/libexec/ipv6-toggle-helper` (root:root 0755) + ação polkit
  `br.com.blendtecnologia.ipv6toggle.run` em
  `/usr/share/polkit-1/actions/br.com.blendtecnologia.ipv6toggle.policy`, com `exec.path` fixo.
* Aceita exatamente um argumento: `enable`, `disable` ou `status` (o resto sai com erro 2).
* Não lê ambiente nem arquivos (pkexec limpa o ambiente; `PATH` fixo); só escreve em
  `/proc/sys/net/ipv6/conf/{all,default,lo}/disable_ipv6`.
* `allow_active=yes`: sem senha só em sessão local ativa. Consequência aceita: qualquer programa seu na
  sessão gráfica pode ligar/desligar o IPv6 (nada além disso).

## FortiClient e outras VPNs fora do NetworkManager

Em túnel completo só IPv4, o IPv6 do Wi-Fi sai **fora** do túnel. Os dois modos fecham isso (sem IPv6
na saída física). O híbrido também desliga o IPv6 no próprio túnel. Se o `reapply` falhar, o script
**não** reconecta sozinho (avisa); a mudança vale na próxima conexão.

## Observação: `sysctl` manual

`sudo sysctl -w net.ipv6.conf.all.disable_ipv6=1` não persiste: volta no reboot. Sem o auxiliar, o
toggle não consegue desfazê-lo e mostra "desligado"/"parcial" até reiniciar.
