# O que falta para publicar

Nada foi publicado: não há remoto configurado e nenhum push foi feito.

## Repositório (GitHub ou GitLab)
1. Crie o projeto vazio (sem README/LICENSE gerados) e adicione o remoto:
   `git remote add origin <url>` → `git push -u origin main`.
2. **GitHub**: os workflows em `.github/workflows/` passam a rodar sozinhos (`macos-latest` para o app,
   `ubuntu-latest` para a extensão, `windows-latest` para o app do Windows). **GitLab**: descomente `.gitlab-ci.yml` e confira as tags dos runners
   (macOS exige runner macOS).
3. Em `linux/ipv6-toggle@blendtecnologia.com.br/metadata.json`, adicione `"url": "<url do repositório>"`
   (o extensions.gnome.org usa esse campo) e, se quiser, ajuste o autor/e-mail dos commits.
4. Releases: anexe `linux/dist/ipv6-toggle@blendtecnologia.com.br.shell-extension.zip`,
   `linux/dist/ipv6-toggle-helper-1.tar.gz`, `macos/dist/IPv6Toggle-1-macos.zip` e
   `windows/artifacts/IPv6Toggle-1.0.0-win-x64.zip` (+ `.sha256`; gerado por `make -C windows zip` ou pelo
   artefato do workflow `windows.yml`).

## extensions.gnome.org (Linux)
* Conta em extensions.gnome.org → "Upload Extension" com o zip do `make -C linux pack`.
* A revisão do GNOME é manual e **costuma recusar** extensões que: executem binários/scripts externos sem
  necessidade, incluam binários, ou tenham código ofuscado. Esta extensão chama um script bash empacotado
  (`bin/ipv6-toggle`, que usa `nmcli`) — isso exige justificativa na submissão (explique que é para
  alternar o IPv6 via NetworkManager sem root) e pode pedir ajustes (ex.: trocar o script por chamadas diretas
  ao D-Bus do NetworkManager em GJS). O auxiliar de kernel (pkexec) **não** vai no zip, o que ajuda.
* Requisitos que já cumprimos: UUID com domínio próprio, `shell-version` 45–50, licença GPL, sem schemas/binários.
* Pendências possíveis: `url` no metadata, descrição em inglês (a revisão é em inglês), captura de tela.

## macOS
* Distribuição para amigos sem notarização: zip + aviso do Gatekeeper (README do macOS).
* Distribuição "limpa": assinar com **Developer ID Application** e notarizar (`macos/notarize.sh`,
  usa a conta Apple Developer que o Samuel já tem). Não está na App Store (precisaria de sandbox,
  incompatível com `networksetup` como admin).

## Windows
* Distribuição para amigos sem assinatura: zip + aviso do SmartScreen ("Mais informações → Executar assim mesmo";
  ver `windows/README.md`). Publique o `.sha256` junto.
* Distribuição "limpa": assinar o `.exe` com certificado de assinatura de código (OV/EV ou Azure Trusted Signing)
  e, depois, enviar um manifesto ao `microsoft/winget-pkgs` apontando para o zip da Release.
