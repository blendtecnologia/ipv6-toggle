# SPDX-License-Identifier: GPL-2.0-or-later
# Alvos do app macOS. `test` e `lint` funcionam no Linux (com toolchain Swift); `app`/`zip` só no macOS.
SWIFT ?= swift

.PHONY: all test build app zip lint clean

all: lint test

test:
	$(SWIFT) test

build:
	$(SWIFT) build

# Monta dist/IPv6Toggle.app e dist/IPv6Toggle-<versão>-macos.zip (macOS 13+).
app zip:
	./build.sh

lint:
	python3 -c 'import plistlib,sys; p=plistlib.load(open("Resources/Info.plist","rb")); assert p["CFBundleIdentifier"]=="br.com.blendtecnologia.ipv6toggle"; assert p["LSUIElement"] is True; assert p["LSMinimumSystemVersion"]=="13.0"; print("Info.plist ok")'
	@if command -v shellcheck >/dev/null; then shellcheck -S warning build.sh notarize.sh && echo "shellcheck ok"; else echo "(shellcheck ausente; pulado)"; fi

clean:
	rm -rf .build dist
