# SPDX-License-Identifier: GPL-2.0-or-later
# Makefile raiz: delega para linux/, macos/ e windows/.
#   make test | lint | pack | clean   → Linux (+ testes macOS se houver `swift`, + Windows se houver `dotnet`)
#   make linux-<alvo>                 → make -C linux <alvo>   (ex.: make linux-pack)
#   make macos-<alvo>                 → make -C macos <alvo>   (ex.: make macos-test; macos-app só no Mac)
#   make windows-<alvo>               → make -C windows <alvo> (ex.: make windows-test, make windows-zip; cross-compila, não executa)

.PHONY: all test lint pack clean test-linux test-macos test-windows check-version

all: lint test pack

lint: check-version
	$(MAKE) -C linux lint
	$(MAKE) -C macos lint

# As três plataformas precisam ter a mesma versão (o release.yml também confere).
check-version:
	@w=$$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' windows/Directory.Build.props); \
	 m=$$(tr -d '[:space:]' < macos/VERSION); \
	 l=$$(python3 -c 'import json;print(json.load(open("linux/ipv6-toggle@blendtecnologia.com.br/metadata.json"))["version-name"])'); \
	 if [ "$$w" = "$$m" ] && [ "$$m" = "$$l" ]; then echo "versão $$w ok (linux, macos, windows)"; \
	 else echo "versões diferentes: windows=$$w macos=$$m linux=$$l" >&2; exit 1; fi

test: test-linux test-macos test-windows

test-linux:
	$(MAKE) -C linux test

test-macos:
	@if command -v swift >/dev/null; then $(MAKE) -C macos test; else echo "(swift ausente: testes do macOS pulados)"; fi

test-windows:
	@if command -v dotnet >/dev/null; then $(MAKE) -C windows test; else echo "(dotnet ausente: testes do Windows pulados)"; fi

pack:
	$(MAKE) -C linux pack

clean:
	$(MAKE) -C linux clean
	$(MAKE) -C macos clean
	@if command -v dotnet >/dev/null || [ -d windows/artifacts ]; then $(MAKE) -C windows clean; fi

linux-%:
	$(MAKE) -C linux $*

macos-%:
	$(MAKE) -C macos $*

windows-%:
	$(MAKE) -C windows $*
