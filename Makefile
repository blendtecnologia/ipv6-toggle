# SPDX-License-Identifier: GPL-2.0-or-later
# Makefile raiz: delega para linux/ e macos/.
#   make test | lint | pack | clean   → Linux (+ testes macOS se houver `swift`)
#   make linux-<alvo>                 → make -C linux <alvo>   (ex.: make linux-pack)
#   make macos-<alvo>                 → make -C macos <alvo>   (ex.: make macos-test; macos-app só no Mac)

.PHONY: all test lint pack clean test-linux test-macos

all: lint test pack

lint:
	$(MAKE) -C linux lint
	$(MAKE) -C macos lint

test: test-linux test-macos

test-linux:
	$(MAKE) -C linux test

test-macos:
	@if command -v swift >/dev/null; then $(MAKE) -C macos test; else echo "(swift ausente: testes do macOS pulados)"; fi

pack:
	$(MAKE) -C linux pack

clean:
	$(MAKE) -C linux clean
	$(MAKE) -C macos clean

linux-%:
	$(MAKE) -C linux $*

macos-%:
	$(MAKE) -C macos $*
