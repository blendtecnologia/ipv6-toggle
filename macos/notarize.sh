#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-2.0-or-later
# Notariza e grampeia o app (precisa de conta Apple Developer e assinatura "Developer ID Application").
# NÃO TESTADO neste repositório (feito sem acesso a um Mac). Uso, depois de configurar as credenciais:
#   xcrun notarytool store-credentials "ipv6toggle-notary" --apple-id SEU@ID --team-id TEAMID --password APP_SPECIFIC_PASSWORD
#   SIGN_IDENTITY="Developer ID Application: Samuel Edson (TEAMID)" NOTARY_PROFILE=ipv6toggle-notary NOTARIZE=1 ./build.sh
set -euo pipefail
APP="${1:?uso: notarize.sh IPv6Toggle.app zip}"
ZIP="${2:?uso: notarize.sh IPv6Toggle.app zip}"
PROFILE="${NOTARY_PROFILE:?defina NOTARY_PROFILE (perfil do notarytool store-credentials)}"
xcrun notarytool submit "$ZIP" --keychain-profile "$PROFILE" --wait
xcrun stapler staple "$APP"
xcrun stapler validate "$APP"
# O zip precisa ser refeito para conter o ticket grampeado.
rm -f "$ZIP"
ditto -c -k --sequesterRsrc --keepParent "$APP" "$ZIP"
spctl --assess --type execute --verbose=2 "$APP"
