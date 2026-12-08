# SPDX-License-Identifier: GPL-2.0-or-later
UUID    := ipv6-toggle@blendtecnologia.com.br
SRC     := $(UUID)
DIST    := dist
ZIP     := $(DIST)/$(UUID).shell-extension.zip
VERSION := $(shell python3 -c 'import json;print(json.load(open("$(SRC)/metadata.json"))["version"])')
VERSION_NAME := $(shell python3 -c 'import json;m=json.load(open("$(SRC)/metadata.json"));print(m.get("version-name", m["version"]))')
HELPER_TGZ := $(DIST)/ipv6-toggle-helper-$(VERSION_NAME).tar.gz
EXT_FILES := $(shell find $(SRC) -type f | sort)
SHELL_SCRIPTS := install.sh uninstall.sh $(SRC)/bin/ipv6-toggle helper/install-helper.sh \
                 helper/uninstall-helper.sh helper/ipv6-toggle-helper tests/run-tests.sh tests/fake-nmcli tests/check-pack.sh

.PHONY: all pack pack-helper install uninstall test lint clean

all: lint test pack

# Mesma estrutura do "gnome-extensions pack": extension.js e metadata.json na raiz do zip,
# mais ui.js, stylesheet.css, bin/ e icons/ (SVGs gerados por ../tools/icon/make_icons.py).
$(ZIP): $(EXT_FILES)
	@mkdir -p $(DIST)
	@rm -f $@
	cd $(SRC) && zip -X -q -r ../$@ . -x '*~' '*.swp'
	@echo "Gerado $@"
	@unzip -l $@

pack: $(ZIP)

# Auxiliar de kernel: fica FORA do zip da extensão e é instalado à parte (sudo).
pack-helper:
	@mkdir -p $(DIST)
	tar -czf $(HELPER_TGZ) --transform 's,^helper,ipv6-toggle-helper-$(VERSION_NAME),' helper
	@echo "Gerado $(HELPER_TGZ)"

install: pack
	./install.sh --zip $(ZIP)

uninstall:
	./uninstall.sh

test:
	tests/run-tests.sh
	@if command -v node >/dev/null; then node --test tests/ui.test.mjs; else echo "(node ausente: testes de ui.js pulados)"; fi
	@unzip -l $(ZIP) >/dev/null 2>&1 && tests/check-pack.sh $(ZIP) || echo "(pack ainda não gerado; check do zip pulado)"

lint:
	shellcheck -S warning $(SHELL_SCRIPTS)
	python3 -c 'import json,re,sys; m=json.load(open("$(SRC)/metadata.json")); assert m["uuid"]=="$(UUID)", m["uuid"]; assert isinstance(m["version"], int); assert m.get("url","").startswith("https://"); assert m.get("author-url","").startswith("https://"); assert m.get("author"); assert re.fullmatch(r"[0-9]+[.][0-9]+[.][0-9]+", m.get("version-name","")); print("metadata.json ok")'
	python3 -c 'import glob,xml.dom.minidom as x; fs=glob.glob("$(SRC)/icons/*.svg"); assert len(fs)==4, fs; [x.parse(f) for f in fs+glob.glob("helper/*.policy")]; print("svg/policy ok")'
	@if command -v gjs >/dev/null; then \
	  gjs -c "const s=new TextDecoder().decode(imports.gi.GLib.file_get_contents('$(SRC)/extension.js')[1]).replace(/^import .*$$/mg,'').replace(/^export default /m,''); new Function(s); print('extension.js ok (gjs)');"; \
	elif command -v node >/dev/null; then \
	  cp $(SRC)/extension.js $(DIST)/.check.mjs 2>/dev/null || { mkdir -p $(DIST); cp $(SRC)/extension.js $(DIST)/.check.mjs; }; \
	  node --check $(DIST)/.check.mjs && rm -f $(DIST)/.check.mjs && echo "extension.js ok (node)"; \
	  node --input-type=module -e "await import('$(abspath $(SRC))/ui.js')" && echo "ui.js ok (node)"; \
	else echo "sem gjs/node: check de sintaxe do JS pulado"; fi

clean:
	rm -rf $(DIST)
