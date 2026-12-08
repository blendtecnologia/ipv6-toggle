# SPDX-License-Identifier: GPL-2.0-or-later
# © 2026 Samuel Edson / Blend Tecnologia
#
# Build no Linux/macOS (cross-compila para Windows; nada aqui executa o app).
# Requer o .NET 8 SDK. Para Windows use build.ps1.
#   make test      testes da biblioteca (xUnit)
#   make build     compila tudo (o app WinForms usa EnableWindowsTargeting)
#   make publish   artifacts/publish/IPv6Toggle.exe (win-x64, autocontido, arquivo único)
#   make zip       artifacts/IPv6Toggle-<versão>-windows-x64.zip (+ .sha256)
#   make icon      regenera assets/ipv6toggle.ico (Python + Pillow)
#   make clean

DOTNET  ?= dotnet
CONFIG  ?= Release
RID     ?= win-x64
VERSION := $(shell sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)
ZIP     := artifacts/IPv6Toggle-$(VERSION)-windows-$(subst win-,,$(RID)).zip

.PHONY: all restore build test publish zip icon clean
all: test zip

restore:
	$(DOTNET) restore IPv6Toggle.sln

build: restore
	$(DOTNET) build IPv6Toggle.sln -c $(CONFIG) --no-restore

test: build
	$(DOTNET) test tests/IPv6Toggle.Core.Tests -c $(CONFIG) --no-build

publish: restore
	rm -rf artifacts/publish
	$(DOTNET) publish src/IPv6Toggle.App -c $(CONFIG) -r $(RID) --self-contained \
		-p:PublishSingleFile=true -o artifacts/publish

zip: publish
	rm -rf artifacts/zip-stage "$(ZIP)" "$(ZIP).sha256"
	mkdir -p artifacts/zip-stage
	cp artifacts/publish/IPv6Toggle.exe README.md artifacts/zip-stage/
	if [ -f LICENSE ]; then cp LICENSE artifacts/zip-stage/; elif [ -f ../LICENSE ]; then cp ../LICENSE artifacts/zip-stage/; fi
	cd artifacts/zip-stage && zip -q -9 -X ../$(notdir $(ZIP)) *
	rm -rf artifacts/zip-stage
	cd artifacts && sha256sum $(notdir $(ZIP)) > $(notdir $(ZIP)).sha256
	@echo "Pronto: $(ZIP)"; cat "$(ZIP).sha256"

icon:
	python3 tools/make_icon.py

clean:
	rm -rf artifacts
	find src tests -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
