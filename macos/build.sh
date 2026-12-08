#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-2.0-or-later
# Compila o app, monta o .app, assina (ad-hoc por padrão) e gera o zip. Roda só no macOS 13+.
#
# Variáveis:
#   ARCHS="arm64 x86_64"   arquiteturas (padrão: universal). Ex.: ARCHS=arm64 para compilar mais rápido.
#   SIGN_IDENTITY="-"      "-" = ad-hoc (padrão). Para distribuição: "Developer ID Application: Nome (TEAMID)".
#   NOTARIZE=1             depois do zip, envia à Apple e grampeia (veja notarize.sh; precisa de NOTARY_PROFILE).
set -euo pipefail
cd "$(dirname "$0")"

[ "$(uname -s)" = Darwin ] || { echo "build.sh só roda no macOS (swift test funciona no Linux)." >&2; exit 1; }

APP_NAME="IPv6Toggle"
BUNDLE_ID="br.com.blendtecnologia.ipv6toggle"
VERSION="$(tr -d '[:space:]' < VERSION)"
ARCHS="${ARCHS:-arm64 x86_64}"
SIGN_IDENTITY="${SIGN_IDENTITY:--}"
DIST="dist"
APP="$DIST/$APP_NAME.app"
case "$ARCHS" in
  "arm64 x86_64"|"x86_64 arm64") ARCH_TAG="universal" ;;
  *) ARCH_TAG="${ARCHS// /-}" ;;
esac
ZIP="$DIST/$APP_NAME-$VERSION-macos-$ARCH_TAG.zip"

ARCH_FLAGS=()
for a in $ARCHS; do ARCH_FLAGS+=(--arch "$a"); done

echo "==> swift build -c release (${ARCHS})"
swift build -c release --product "$APP_NAME" "${ARCH_FLAGS[@]}"
BIN="$(swift build -c release --product "$APP_NAME" "${ARCH_FLAGS[@]}" --show-bin-path)/$APP_NAME"
[ -x "$BIN" ] || { echo "binário não encontrado: $BIN" >&2; exit 1; }

echo "==> montando $APP"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$BIN" "$APP/Contents/MacOS/$APP_NAME"
sed "s/@VERSION@/$VERSION/g" Resources/Info.plist > "$APP/Contents/Info.plist"
printf 'APPL????' > "$APP/Contents/PkgInfo"
plutil -lint "$APP/Contents/Info.plist"

echo "==> assinando (identidade: $SIGN_IDENTITY)"
SIGN_ARGS=(--force --sign "$SIGN_IDENTITY" --identifier "$BUNDLE_ID")
if [ "$SIGN_IDENTITY" != "-" ]; then SIGN_ARGS+=(--options runtime --timestamp); fi
codesign "${SIGN_ARGS[@]}" "$APP"
codesign --verify --strict --verbose=2 "$APP"

echo "==> gerando $ZIP"
rm -f "$ZIP"
ditto -c -k --sequesterRsrc --keepParent "$APP" "$ZIP"

if [ "${NOTARIZE:-0}" = 1 ]; then
  ./notarize.sh "$APP" "$ZIP"
fi

echo "Pronto:"
echo "  app: $APP"
echo "  zip: $ZIP"
[ "$SIGN_IDENTITY" = "-" ] && echo "  (assinatura ad-hoc: sem notarização; amigos precisam de botão direito > Abrir — veja o README)"
exit 0
