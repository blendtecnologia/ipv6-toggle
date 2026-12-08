# Como publicar uma versão

O repositório está em https://github.com/blendtecnologia/ipv6-toggle. Os workflows de CI (`linux.yml`,
`macos.yml`, `windows.yml`) rodam a cada push que mexe na pasta da plataforma, e o `release.yml` gera
os pacotes e a Release.

## Lançar uma versão (ex.: 1.0.1)

1. Atualize a versão **igual nas três plataformas**. O `release.yml` confere e falha se divergirem:
   * `windows/Directory.Build.props` → `<Version>1.0.1</Version>`
   * `macos/VERSION` → `1.0.1`
   * `linux/ipv6-toggle@blendtecnologia.com.br/metadata.json` → `"version-name": "1.0.1"` e **some 1** ao
     `"version"` inteiro, que o extensions.gnome.org exige que só cresça.
2. Mova as entradas de `[Não lançado]` para `## [1.0.1] - AAAA-MM-DD` no `CHANGELOG.md` e troque `1.0.0` pela nova
   versão nos links de download do `README.md` (os nomes dos arquivos levam a versão).
3. Commit e push na `main`, e espere os três CIs ficarem verdes.
4. Crie e envie a tag anotada:
   ```bash
   git tag -a v1.0.1 -m "IPv6 Toggle 1.0.1"
   git push origin v1.0.1
   ```
5. O `release.yml` compila Linux (ubuntu), macOS (universal, ad-hoc) e Windows (x64), gera o `SHA256SUMS.txt`
   e cria a Release com as notas de `.github/release-notes.md`.
   Ensaio sem publicar: *Actions → release → Run workflow* com o campo `tag` vazio. Os pacotes ficam como artefato.

## Assets da release (nomes fixos, com a versão)

| Arquivo | Origem |
|---|---|
| `IPv6Toggle-<v>-linux-gnome-extension.zip` | `make -C linux pack` (`linux/dist/ipv6-toggle@blendtecnologia.com.br.shell-extension.zip`, renomeado) |
| `IPv6Toggle-<v>-linux-kernel-helper.tar.gz` | `make -C linux pack-helper` (`linux/dist/ipv6-toggle-helper-<v>.tar.gz`, renomeado) |
| `IPv6Toggle-<v>-macos-universal.zip` | `macos/build.sh` (arm64 + x86_64, assinatura ad-hoc) |
| `IPv6Toggle-<v>-windows-x64.zip` | `windows/build.ps1` ou `make -C windows zip` |
| `SHA256SUMS.txt` | gerado no job `release` |

Os links `https://github.com/blendtecnologia/ipv6-toggle/releases/latest/download/<arquivo>` do README sempre apontam para a release
marcada como *latest*.

## GitLab (opcional)
Descomente `.gitlab-ci.yml` e confira as tags dos runners (macOS e Windows exigem runners próprios ou SaaS).

## extensions.gnome.org (Linux)
* Conta em extensions.gnome.org → "Upload Extension" com o zip do `make -C linux pack`.
* A revisão do GNOME é manual e **costuma recusar** extensões que executem binários ou scripts externos sem
  necessidade, incluam binários ou tenham código ofuscado. Esta extensão chama um script bash empacotado
  (`bin/ipv6-toggle`, que usa `nmcli`). Isso exige justificativa na submissão: explique que é para
  alternar o IPv6 via NetworkManager sem root. A revisão pode pedir ajustes, por exemplo trocar o script por chamadas diretas
  ao D-Bus do NetworkManager em GJS. O auxiliar de kernel (pkexec) **não** vai no zip, o que ajuda.
* Requisitos que já cumprimos: UUID com domínio próprio, `shell-version` 45–50, `url` e `version-name` no metadata,
  licença GPL, sem schemas nem binários.
* Pendências possíveis: descrição em inglês (a revisão é em inglês), captura de tela.

## macOS
* Hoje: zip com assinatura ad-hoc + aviso do Gatekeeper (README do macOS).
* Distribuição "limpa": assinar com **Developer ID Application** e notarizar (`macos/notarize.sh`,
  usa a conta Apple Developer que o Samuel já tem). Fora da App Store, porque ela exige sandbox,
  incompatível com `networksetup` como admin.

## Windows
* Hoje: zip com exe não assinado + aviso do SmartScreen ("Mais informações → Executar assim mesmo";
  ver `windows/README.md`). O `SHA256SUMS.txt` vai junto na release.
* Distribuição "limpa": assinar o `.exe` com certificado de assinatura de código (OV/EV ou Azure Trusted Signing)
  e, depois, enviar um manifesto ao `microsoft/winget-pkgs` apontando para o zip da Release.
