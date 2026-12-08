# IPv6 Toggle para Windows

Ícone **IP / v6** na área de notificação (perto do relógio) que **liga e desliga o IPv6 com um clique** e mostra o estado atual.
Faz parte do projeto IPv6 Toggle (`br.com.blendtecnologia.ipv6toggle`), que também tem versões para Linux (extensão GNOME) e macOS.

| Ícone | Significado |
|---|---|
| **IP/v6 verde** | IPv6 ligado em todos os adaptadores ativos |
| **IP/v6 cinza com risco vermelho** | IPv6 desligado em todos |
| **IP/v6 âmbar** | parcial: ligado em alguns adaptadores e desligado em outros |
| **"?" cinza claro** | não foi possível ler o estado |
| **? cinza** | nenhum adaptador físico ativo (ou falha ao ler) |

> **Status honesto:** **ainda não foi usado num PC com Windows.** A lógica (leitura do estado, decisão on/off/parcial,
> validação de argumentos) tem 98 testes automatizados que passam. No CI (Windows do GitHub), o exe é compilado, inicia,
> recusa argumentos inválidos e lê os adaptadores de verdade. **Não testados:** o ícone na bandeja, o menu, o UAC e a troca real do IPv6.
> Veja [Limitações](#limitações) e [Como testar](#como-testar-num-pc-com-windows).

## Requisitos

- Windows 10 ou 11, 64 bits (x64). No Windows 11 ARM roda via emulação x64.
- Nada para instalar: o `.exe` é autocontido (inclui o .NET 8).

## Instalar

1. Baixe [`IPv6Toggle-1.0.0-windows-x64.zip`](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/IPv6Toggle-1.0.0-windows-x64.zip) da [última release](https://github.com/blendtecnologia/ipv6-toggle/releases/latest) e extraia, por exemplo, em `C:\Users\<você>\AppData\Local\Programs\IPv6Toggle\`.
   Não rode de dentro do zip nem de uma pasta que você apaga depois: a opção "Iniciar com o Windows" grava o caminho do `.exe`.
2. Opcional, mas recomendado: compare `Get-FileHash .\IPv6Toggle-1.0.0-windows-x64.zip` com a linha correspondente do [`SHA256SUMS.txt`](https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/SHA256SUMS.txt).
3. Execute `IPv6Toggle.exe`. O ícone aparece na bandeja; se não estiver visível, clique na seta `^` da bandeja e arraste-o para a barra.

### Aviso do SmartScreen

O `.exe` **não é assinado digitalmente**, então o Windows pode mostrar "O Windows protegeu seu computador" na primeira execução.
Clique em **Mais informações → Executar assim mesmo**. Isso só aparece porque não há certificado de assinatura (ver [Trabalho futuro](#trabalho-futuro)); o código-fonte está neste repositório e o hash do zip permite conferir o arquivo.
Se baixou o zip pelo navegador, também pode ajudar: botão direito no zip → Propriedades → marcar **Desbloquear** antes de extrair.

## Usar

- **Clique esquerdo**: alterna. Ligado → desliga; desligado → liga; parcial → desliga.
- **Clique direito**: menu em português simples (textos em `src/IPv6Toggle.Core/UiText.cs`):
  - **IPv6** (marcado = ligado) e uma linha explicando o estado ("Ligado: sua conexão usa IPv4 e IPv6",
    "Desligado: só IPv4. Útil com VPN para evitar vazamentos" ou "Parcial: desligado em algumas redes")
  - **Suas redes**: cada adaptador com o estado, por exemplo `Wi-Fi: Desligado` ou `Cabo de rede: Ligado (desconectado)`
  - **Detalhes técnicos**: valores crus por adaptador, **Abrir log**, **Abrir pasta de configuração**, **Atualizar** e, no fim, **Versão** (do assembly) e **Autor: Blend Tecnologia**, que abrem https://blendtecnologia.com.br
  - **Restaurar estado original**: volta cada adaptador ao estado de antes do primeiro "desligar" (veja abaixo)
  - **Iniciar com o Windows** (marca/desmarca)
  - **Sair**
- Ao alternar, o Windows mostra a janela do **UAC** pedindo permissão de administrador. É esperado: mudar a configuração de rede exige admin (veja [Como funciona](#como-funciona)). Se você negar, nada muda.
- O estado é relido a cada ~20 s, quando a rede muda e sempre que você abre o menu. Mudanças feitas por outras ferramentas aparecem no ícone.

### Quais adaptadores são afetados

Por padrão: **somente adaptadores físicos que estão conectados** (Wi-Fi, Ethernet, USB Ethernet...), os mesmos que `Get-NetAdapter -Physical` lista.
**Não mexe** em adaptadores virtuais: Hyper-V (`vEthernet`), WSL, VirtualBox/VMware, VPN (FortiClient, OpenVPN, WireGuard...), loopback.

Para mudar isso, crie `%LOCALAPPDATA%\IPv6Toggle\config.json` (o app lê a cada operação; comentários e vírgula final são aceitos):

```json
{
  "includeAdapters": ["Fortinet SSL VPN"],
  "excludeAdapters": ["Ethernet 2"]
}
```

- `includeAdapters`: nomes de adaptadores **virtuais** que também devem ser gerenciados (o nome é o que aparece em `Get-NetAdapter`, coluna *Name*, sem diferenciar maiúsculas).
- `excludeAdapters`: nomes de adaptadores que o app deve ignorar por completo.

### Estado original e "Restaurar"

Antes do **primeiro** "desligar", o app salva o estado de cada adaptador em `%LOCALAPPDATA%\IPv6Toggle\original-state.json`. "Restaurar estado original" coloca cada um de volta como estava (identificado pelo GUID da interface, então renomear o adaptador não atrapalha) e apaga o arquivo. "Ligar IPv6" liga tudo, mas não apaga esse arquivo.

## Desinstalar

1. Menu do ícone → desmarque **Iniciar com o Windows** → **Sair**.
2. Se quiser deixar o IPv6 como estava: antes de sair, use **Restaurar estado original** (ou **Ligar IPv6**).
3. Apague a pasta onde extraiu o `.exe` e, opcionalmente, `%LOCALAPPDATA%\IPv6Toggle`.

Se tiver apagado o `.exe` sem desmarcar o início automático, remova o valor `IPv6Toggle` em `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` (ou em *Configurações → Aplicativos → Inicialização*).
Para religar o IPv6 manualmente num PowerShell de administrador: `Get-NetAdapter -Physical | Enable-NetAdapterBinding -ComponentID ms_tcpip6`.

## Como funciona

- **Leitura (sem admin):** um script do Windows PowerShell 5.1 lista os adaptadores (`Get-NetAdapter`), marca os físicos (`-Physical`) e lê a binding `ms_tcpip6` (`Get-NetAdapterBinding`) em JSON. A biblioteca `IPv6Toggle.Core` interpreta o JSON e decide o estado.
- **Escrita (com admin, via UAC):** o app roda como usuário comum. Ao alternar, relança **o próprio `.exe`** com `runas` (isso dispara o UAC) no modo helper:
  `IPv6Toggle.exe --apply off --if 12,15`.
  O helper não tem janela. Ele (1) confere que está elevado, (2) valida a linha de comando com uma gramática estrita, (3) relê os adaptadores reais, (4) recusa qualquer `ifIndex` que não exista ou não seja gerenciável (virtual, excluído ou sem IPv6) e (5) executa
  `Get-NetAdapter -InterfaceIndex 12,15 | Disable-NetAdapterBinding -ComponentID ms_tcpip6 -Confirm:$false`.
- **Sem injeção:** o helper só aceita **números** (`ifIndex`, 1 a 9 dígitos ASCII, no máximo 32) e as palavras fixas `on`/`off`. Nomes de adaptador nunca são passados na linha de comando nem entram no texto do script PowerShell, que só contém os verbos fixos e os inteiros já validados. O script vai por `-EncodedCommand`, sem aspas para escapar.
- O resultado do helper volta pelo código de saída (0 ok; 2 argumentos; 3 sem admin; 4 validação; 5 PowerShell falhou; 6 não leu os adaptadores). Falhas ficam em `%LOCALAPPDATA%\IPv6Toggle\helper.log`.

### Por que não usar o registro (`DisabledComponents`)?

Existe a chave `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\DisabledComponents`, que desliga o IPv6 (parcial ou totalmente) para o sistema todo. Não usamos porque:

- **exige reiniciar o computador** para valer, o que é ruim para um "toggle de um clique";
- mexe no sistema inteiro, incluindo loopback, túneis e componentes que dependem de IPv6;
- a **Microsoft desaconselha desligar o IPv6 totalmente** (`0xFF`): alguns componentes do Windows dependem dele e podem deixar de funcionar, e a orientação oficial (artigo KB 929852) é preferir IPv4 sobre IPv6 (`0x20`) em vez de desligar.

Desmarcar a binding `ms_tcpip6` no adaptador é o mesmo que desmarcar "Protocolo IP Versão 6 (TCP/IPv6)" nas propriedades da conexão: vale na hora, só no adaptador escolhido, e é fácil de desfazer. (O IPv6 de loopback `::1` e de adaptadores virtuais continua existindo; isso é intencional na versão 1.)

## Limitações

- **Não testado num PC real.** Só no CI (compila, testes, o exe inicia e lê os adaptadores); a bandeja, o UAC, a troca do IPv6 e o ícone ainda precisam de um teste em PC.
- **UAC a cada alternância.** Na versão 1 não há serviço em segundo plano. (Veja o trabalho futuro.)
- **Se o administrador do UAC for outra conta** (você é usuário padrão e digita a senha de um admin), o helper roda no perfil dele: o `config.json` do *seu* perfil não é visto lá. Adaptadores físicos funcionam normalmente; incluir adaptadores virtuais só funciona se o `config.json` existir também no perfil do administrador. O estado original é salvo pelo app (no seu perfil), não pelo helper.
- Só adaptadores **conectados** são alternados; um adaptador desconectado (por exemplo, Ethernet sem cabo) fica como está até você restaurar.
- Não mexe em VPN/virtuais a menos que estejam em `includeAdapters`. Alguns drivers de VPN refazem a configuração ao reconectar.
- Windows PowerShell 5.1 (`powershell.exe`) precisa existir (vem com o Windows 10/11). Em máquinas com política de grupo que bloqueia o PowerShell, o app não funciona.
- Políticas corporativas, antivírus ou EDR podem questionar um `.exe` não assinado que se relança como administrador.
- Idioma da interface: português (Brasil).
- O `.exe` autocontido tem ~65 MB (inclui o .NET 8 e o WinForms; o WinForms não suporta *trimming*). Para um `.exe` de ~1 MB, use `build.ps1 -FrameworkDependent` (exige o .NET 8 Desktop Runtime instalado).
- Só x64 (sem build nativo ARM64).

## Trabalho futuro

- **Serviço do Windows + named pipe** para eliminar o UAC a cada clique: um serviço pequeno (LocalSystem), instalado uma vez com admin, expõe um *named pipe* com ACL restrita ao usuário interativo e aceita apenas `on|off` para adaptadores elegíveis (a mesma validação do helper). O app de bandeja passaria a falar com o serviço. É o equivalente do auxiliar de kernel + polkit do Linux.
- **Assinatura de código:** certificado OV/EV (ou [Azure Trusted Signing](https://learn.microsoft.com/azure/trusted-signing/)) para remover o aviso do SmartScreen e permitir `signtool` no CI.
- **Distribuição via winget:** manifesto em [`microsoft/winget-pkgs`](https://github.com/microsoft/winget-pkgs) apontando para o zip da Release (exige URL estável e SHA-256; fica bem melhor com o exe assinado). Também dá para considerar MSIX ou um instalador (Inno Setup).
- Excluir/incluir adaptadores pela interface; atalho de teclado global; build ARM64; textos em inglês.

## Como testar num PC com Windows

1. Extraia o zip e execute `IPv6Toggle.exe`. Confira que o ícone **IP / v6** aparece (verde se o IPv6 estiver ligado).
2. Clique com o botão direito: o menu deve listar seu Wi-Fi/Ethernet com o estado do IPv6.
3. Clique esquerdo: o UAC aparece; ao aceitar, o ícone deve ficar cinza com risco e aparecer o aviso "IPv6 desligado.". Confira em PowerShell: `Get-NetAdapterBinding -ComponentID ms_tcpip6` (a coluna *Enabled* do seu adaptador deve ser `False`) e, se quiser, `ipconfig` (sem endereço IPv6 no adaptador).
4. Clique de novo: liga outra vez. Teste negar o UAC (deve avisar "Operação cancelada" e nada mudar).
5. **Restaurar estado original**, **Iniciar com o Windows** (reinicie a sessão e veja se o ícone volta) e **Sair**.
6. Se tiver VPN (FortiClient, por exemplo): conecte, alterne e veja se a VPN continua de pé; o adaptador da VPN não deve mudar, a menos que esteja em `includeAdapters`.
7. Se algo falhar, mande o conteúdo de `%LOCALAPPDATA%\IPv6Toggle\helper.log`.

## Desenvolvimento

```
windows/
├── IPv6Toggle.sln
├── Directory.Build.props          versão, copyright, licença
├── build.ps1                      build + testes + publish + zip (Windows)
├── Makefile                       o mesmo no Linux/macOS (make test | publish | zip)
├── assets/ipv6toggle.ico          ícone do .exe ("IP / v6" verde; gerado por tools/make_icon.py a partir de ../tools/icon)
├── src/
│   ├── IPv6Toggle.Core/           lógica pura (net8.0): parse, política, estado, validação, scripts
│   └── IPv6Toggle.App/            WinForms: bandeja, UAC (runas), modo helper, autostart, ícones
└── tests/IPv6Toggle.Core.Tests/   xUnit (98 testes)
```

Requer o **.NET 8 SDK**.

```powershell
# Windows
.\build.ps1                       # gera artifacts\IPv6Toggle-<versão>-windows-x64.zip (+ .sha256)
dotnet test tests\IPv6Toggle.Core.Tests
```

```bash
# Linux/macOS (cross-compila para Windows; o app só roda no Windows)
make test
make zip
```

Equivalente manual: `dotnet publish src/IPv6Toggle.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o artifacts/publish`.

O CI (`.github/workflows/windows.yml`, na raiz do repositório) roda `build.ps1` em `windows-latest`, executa os testes, faz um teste de fumaça do `.exe` e anexa o zip como artefato. A release (`release.yml`) publica o mesmo zip.

## Licença

GPL-2.0-or-later. © 2026 Samuel Edson / Blend Tecnologia.
