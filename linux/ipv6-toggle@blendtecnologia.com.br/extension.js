// IPv6 Toggle — extensão GNOME Shell (45–50, módulos ESM).
// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
// Na barra: só o ícone "IP / v6" (verde = ligado, cinza com risco = desligado, âmbar = parcial, "?" = desconhecido).
// Clique esquerdo: liga/desliga. Clique direito: menu.
// Toda a lógica de rede fica em bin/ipv6-toggle (bash + nmcli, sem sudo); os textos ficam em ui.js.

import GObject from 'gi://GObject';
import GLib from 'gi://GLib';
import Gio from 'gi://Gio';
import St from 'gi://St';
import Clutter from 'gi://Clutter';

import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js';
import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import * as PanelMenu from 'resource:///org/gnome/shell/ui/panelMenu.js';
import * as PopupMenu from 'resource:///org/gnome/shell/ui/popupMenu.js';

import * as UI from './ui.js';

Gio._promisify(Gio.Subprocess.prototype, 'communicate_utf8_async');

const POLL_SECONDS = 20;       // pega mudanças feitas fora (ex.: sysctl manual)
const NM_DEBOUNCE_MS = 1500;   // espera o NM assentar após mudanças de conexão
const STATE_CLASSES = ['ipv6-toggle-on', 'ipv6-toggle-off', 'ipv6-toggle-mixed'];

const Ipv6Indicator = GObject.registerClass(
class Ipv6Indicator extends PanelMenu.Button {
    _init(ext) {
        super._init(0.5, UI.TEXT.appName, false);
        // GNOME 50+: o PanelMenu.Button abre o menu por um Clutter.ClickGesture (qualquer botão) e não
        // tem mais vfunc_event próprio. Desligamos o gesto e tratamos os cliques em vfunc_event abaixo.
        this._ownClicks = Boolean(this._clickGesture);
        this._clickGesture?.set_enabled(false);
        this._ext = ext;
        this._script = GLib.build_filenamev([ext.path, 'bin', 'ipv6-toggle']);
        this._logFile = GLib.build_filenamev([GLib.get_user_state_dir(), 'ipv6-toggle', 'log']);
        this._busy = false;
        this._cancellable = new Gio.Cancellable();
        this._state = 'unknown';
        this._lastStatus = {conns: [], vpnifs: [], warnings: []};
        this._lastError = null;

        // --- painel: só o ícone, sem texto (SVGs coloridos em icons/, gerados por tools/icon/make_icons.py) ---
        this._icons = {};
        for (const s of ['on', 'off', 'mixed', 'unknown'])
            this._icons[s] = new Gio.FileIcon({file: ext.dir.get_child('icons').get_child(`ipv6-${s}.svg`)});
        this._icon = new St.Icon({
            gicon: this._icons[UI.stateInfo('unknown').icon],
            style_class: 'system-status-icon ipv6-toggle-icon',
            y_align: Clutter.ActorAlign.CENTER,
        });
        // O tema dá "padding: 0 6px" a todo .system-status-icon solto num .panel-button; os indicadores do
        // próprio GNOME ficam dentro de um .panel-status-indicators-box, que zera esse padding. Fazemos igual,
        // para o botão ter a mesma largura dos outros (sem 12 px extras).
        const box = new St.BoxLayout({style_class: 'panel-status-indicators-box'});
        box.add_child(this._icon);
        this.add_child(box);
        this.accessible_name = UI.accessibleName('unknown');

        // --- menu ---
        this.menu.box.add_style_class_name('ipv6-toggle-menu');

        // 1) interruptor + explicação
        this._switch = new PopupMenu.PopupSwitchMenuItem(UI.TEXT.switchLabel, false);
        this._switch.label.add_style_class_name('ipv6-toggle-switch-label');
        // No GNOME 50, setToggleState() também emite 'toggled': ignoramos as mudanças feitas pelo próprio código.
        this._syncingSwitch = false;
        this._switch.connect('toggled', (_item, on) => {
            if (!this._syncingSwitch)
                this._run(on ? 'enable' : 'disable');
        });
        this.menu.addMenuItem(this._switch);

        this._explanation = new PopupMenu.PopupMenuItem(UI.stateInfo('unknown').explanation, {reactive: false, can_focus: false});
        this._explanation.label.add_style_class_name('ipv6-toggle-explanation');
        this._explanation.label.clutter_text.line_wrap = true;
        this.menu.addMenuItem(this._explanation);

        // 2) suas redes
        this.menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem());
        const title = new PopupMenu.PopupMenuItem(UI.TEXT.networksTitle, {reactive: false, can_focus: false});
        title.label.add_style_class_name('ipv6-toggle-section-title');
        this.menu.addMenuItem(title);
        this._networks = new PopupMenu.PopupMenuSection();
        this.menu.addMenuItem(this._networks);

        // 3) detalhes técnicos (submenu fechado)
        this.menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem());
        this._detailsMenu = new PopupMenu.PopupSubMenuMenuItem(UI.TEXT.detailsTitle);
        this.menu.addMenuItem(this._detailsMenu);
        this._detailLines = new PopupMenu.PopupMenuSection();
        this._detailsMenu.menu.addMenuItem(this._detailLines);
        this._detailsMenu.menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem());
        this._detailsMenu.menu.addAction(UI.TEXT.openLog, () => this._openLog());
        this._detailsMenu.menu.addAction(UI.TEXT.refresh, () => this._refresh());
        // versão e autor (do metadata.json); clicar abre o site do autor
        this._detailsMenu.menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem());
        for (const item of UI.aboutItems(ext.metadata))
            this._detailsMenu.menu.addAction(item.text, () => this._openUrl(item.url));

        // Reage a mudanças do NetworkManager (troca de Wi-Fi, VPN, cabo...)
        this._nmSub = Gio.DBus.system.signal_subscribe(
            'org.freedesktop.NetworkManager', 'org.freedesktop.DBus.Properties',
            'PropertiesChanged', '/org/freedesktop/NetworkManager', null,
            Gio.DBusSignalFlags.NONE, () => this._scheduleEnforce());

        this._pollId = GLib.timeout_add_seconds(GLib.PRIORITY_DEFAULT, POLL_SECONDS, () => {
            this._refresh();
            return GLib.SOURCE_CONTINUE;
        });

        this._render();
        this._refresh();
    }

    vfunc_event(event) {
        // Um clique esquerdo alterna direto; os outros botões abrem o menu.
        if (event.type() === Clutter.EventType.BUTTON_PRESS) {
            if (event.get_button() === Clutter.BUTTON_PRIMARY) {
                this._run('toggle');
                return Clutter.EVENT_STOP;
            }
            if (this._ownClicks) {
                this.menu.toggle();
                return Clutter.EVENT_STOP;
            }
        }
        // GNOME 45–49: o Button ainda trata eventos em vfunc_event; no 50+ não há implementação-pai.
        return this._ownClicks ? Clutter.EVENT_PROPAGATE : super.vfunc_event(event);
    }

    async _exec(arg) {
        const proc = new Gio.Subprocess({
            // via /bin/bash: não depende do bit de execução (zips do gnome-extensions podem perdê-lo)
            argv: ['/bin/bash', this._script, arg],
            flags: Gio.SubprocessFlags.STDOUT_PIPE | Gio.SubprocessFlags.STDERR_PIPE,
        });
        proc.init(this._cancellable);
        const [out, err] = await proc.communicate_utf8_async(null, this._cancellable);
        if (!proc.get_successful())
            throw new Error(err?.trim() || `${arg} falhou`);
        return out ?? '';
    }

    _notify(body) {
        Main.notify(UI.TEXT.appName, body);
    }

    async _run(arg) {
        if (this._busy)
            return;
        const before = this._state;
        this._setBusy(true);
        try {
            const st = UI.parseStatus(await this._exec(arg));
            this._lastError = null;
            this._update(st);
            const warnings = UI.friendlyWarnings(st.warnings);
            if (warnings.length)
                this._notify(warnings.join('\n'));
            else if (st.effective === 'mixed')
                this._notify(UI.doneMessage(st.effective));
        } catch (e) {
            if (!e.matches?.(Gio.IOErrorEnum, Gio.IOErrorEnum.CANCELLED)) {
                this._lastError = String(e.message ?? e);
                console.warn(`ipv6-toggle ${arg}: ${this._lastError}`);
                this._notify(UI.errorMessage(arg, before));
                this._render();
            }
        } finally {
            this._setBusy(false);
        }
    }

    async _refresh() {
        if (this._busy)
            return;
        try {
            this._update(UI.parseStatus(await this._exec('status')));
        } catch (e) {
            if (!e.matches?.(Gio.IOErrorEnum, Gio.IOErrorEnum.CANCELLED)) {
                this._lastError = String(e.message ?? e);
                console.warn(`ipv6-toggle: ${this._lastError}`);
                this._state = 'unknown';
                this._render();
            }
        }
    }

    _scheduleEnforce() {
        if (this._debounceId)
            GLib.source_remove(this._debounceId);
        this._debounceId = GLib.timeout_add(GLib.PRIORITY_DEFAULT, NM_DEBOUNCE_MS, () => {
            this._debounceId = 0;
            this._enforce();
            return GLib.SOURCE_REMOVE;
        });
    }

    async _enforce() {
        if (this._busy)
            return;
        try {
            await this._exec('enforce');
        } catch (e) {
            if (!e.matches?.(Gio.IOErrorEnum, Gio.IOErrorEnum.CANCELLED))
                console.warn(`ipv6-toggle enforce: ${e.message ?? e}`);
        }
        this._refresh();
    }

    _openLog() {
        if (!GLib.file_test(this._logFile, GLib.FileTest.EXISTS)) {
            this._notify(UI.TEXT.logMissing);
            return;
        }
        try {
            Gio.AppInfo.launch_default_for_uri(GLib.filename_to_uri(this._logFile, null), null);
        } catch (e) {
            console.warn(`ipv6-toggle abrir log: ${e.message ?? e}`);
            this._notify(UI.TEXT.logOpenFailed);
        }
    }

    _openUrl(url) {
        if (!url)
            return;
        try {
            Gio.AppInfo.launch_default_for_uri(url, null);
        } catch (e) {
            console.warn(`ipv6-toggle abrir site: ${e.message ?? e}`);
            this._notify(UI.TEXT.siteOpenFailed);
        }
    }

    _setBusy(busy) {
        this._busy = busy;
        if (busy) {
            this.add_style_class_name('ipv6-toggle-busy');
            this._switch.setStatus(UI.TEXT.busy);
        } else {
            this.remove_style_class_name('ipv6-toggle-busy');
            this._switch.setStatus(null);
        }
    }

    _update(st) {
        this._lastStatus = st;
        this._state = Object.hasOwn(UI.STATES, st.effective) ? st.effective : 'unknown';
        this._render();
    }

    _render() {
        const st = this._lastStatus;
        const info = UI.stateInfo(this._state);

        // painel
        for (const c of STATE_CLASSES)
            this.remove_style_class_name(c);
        this.add_style_class_name(info.styleClass);
        this._icon.gicon = this._icons[info.icon];
        this.accessible_name = UI.accessibleName(this._state);

        // interruptor + explicação
        if (this._switch.state !== info.switchOn) {
            this._syncingSwitch = true;
            try {
                this._switch.setToggleState(info.switchOn);
            } finally {
                this._syncingSwitch = false;
            }
        }
        this._switch.accessible_name = info.title;
        this._explanation.label.text = info.explanation;
        for (const c of STATE_CLASSES)
            this._explanation.label.remove_style_class_name(c);
        this._explanation.label.add_style_class_name(info.styleClass);

        // suas redes
        this._networks.removeAll();
        const rows = UI.networkRows(st);
        if (!rows.length) {
            const empty = new PopupMenu.PopupMenuItem(UI.TEXT.noNetworks, {reactive: false, can_focus: false});
            empty.label.add_style_class_name('ipv6-toggle-dim');
            this._networks.addMenuItem(empty);
        }
        for (const r of rows) {
            const item = new PopupMenu.PopupImageMenuItem(r.label, r.icon, {reactive: false, can_focus: false});
            item.add_style_class_name('ipv6-toggle-network');
            const state = new St.Label({
                text: r.state,
                style_class: `ipv6-toggle-network-state ${r.state === UI.TEXT.off ? 'ipv6-toggle-off' : r.state.startsWith(UI.TEXT.on) ? 'ipv6-toggle-on' : 'ipv6-toggle-mixed'}`,
                x_expand: true,
                x_align: Clutter.ActorAlign.END,
                y_align: Clutter.ActorAlign.CENTER,
            });
            item.add_child(state);
            item.accessible_name = r.text;
            this._networks.addMenuItem(item);
        }

        // detalhes técnicos
        this._detailLines.removeAll();
        for (const line of UI.technicalLines(st, this._lastError)) {
            const item = new PopupMenu.PopupMenuItem(line, {reactive: false, can_focus: false});
            item.label.add_style_class_name('ipv6-toggle-detail');
            this._detailLines.addMenuItem(item);
        }
    }

    destroy() {
        this._cancellable.cancel();
        if (this._nmSub) {
            Gio.DBus.system.signal_unsubscribe(this._nmSub);
            this._nmSub = 0;
        }
        if (this._pollId) {
            GLib.source_remove(this._pollId);
            this._pollId = 0;
        }
        if (this._debounceId) {
            GLib.source_remove(this._debounceId);
            this._debounceId = 0;
        }
        super.destroy();
    }
});

export default class Ipv6ToggleExtension extends Extension {
    enable() {
        this._indicator = new Ipv6Indicator(this);
        Main.panel.addToStatusArea(this.uuid, this._indicator);
    }

    disable() {
        this._indicator?.destroy();
        this._indicator = null;
    }
}
