// IPv6 Toggle — extensão GNOME Shell (45–50, módulos ESM).
// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Silva / Blend Tecnologia
// Clique esquerdo no ícone: liga/desliga IPv6. Clique direito: menu com detalhes.
// Toda a lógica de rede fica em bin/ipv6-toggle (bash + nmcli, sem sudo).

import GObject from 'gi://GObject';
import GLib from 'gi://GLib';
import Gio from 'gi://Gio';
import St from 'gi://St';
import Clutter from 'gi://Clutter';

import {Extension} from 'resource:///org/gnome/shell/extensions/extension.js';
import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import * as PanelMenu from 'resource:///org/gnome/shell/ui/panelMenu.js';
import * as PopupMenu from 'resource:///org/gnome/shell/ui/popupMenu.js';

Gio._promisify(Gio.Subprocess.prototype, 'communicate_utf8_async');

const POLL_SECONDS = 20;       // pega mudanças feitas fora (ex.: sysctl manual)
const NM_DEBOUNCE_MS = 1500;   // espera o NM assentar após mudanças de conexão

const STATE_TEXT = {
    enabled: 'IPv6 ligado',
    disabled: 'IPv6 desligado',
    mixed: 'IPv6 parcialmente ligado',
    unknown: 'IPv6: estado desconhecido',
};

function parseStatus(text) {
    const st = {conns: [], vpnifs: [], warnings: []};
    for (const line of text.split('\n')) {
        const i = line.indexOf('=');
        if (i < 0)
            continue;
        const key = line.slice(0, i);
        const val = line.slice(i + 1);
        if (key === 'conn') {
            const [uuid, type, dev, method, kernel, global, ...name] = val.split('|');
            st.conns.push({uuid, type, dev, method, kernel, global: global === '1', name: name.join('|')});
        } else if (key === 'vpnif') {
            const [dev, kernel] = val.split('|');
            st.vpnifs.push({dev, kernel});
        } else if (key === 'warning') {
            st.warnings.push(val);
        } else {
            st[key] = val;
        }
    }
    return st;
}

const Ipv6Indicator = GObject.registerClass(
class Ipv6Indicator extends PanelMenu.Button {
    _init(ext) {
        super._init(0.5, 'IPv6 Toggle', false);
        this._ext = ext;
        this._script = GLib.build_filenamev([ext.path, 'bin', 'ipv6-toggle']);
        this._busy = false;
        this._cancellable = new Gio.Cancellable();
        this._state = 'unknown';

        this._icons = {};
        for (const s of ['on', 'off', 'mixed']) {
            this._icons[s] = Gio.icon_new_for_string(
                GLib.build_filenamev([ext.path, 'icons', `ipv6-${s}-symbolic.svg`]));
        }

        const box = new St.BoxLayout({style_class: 'panel-status-menu-box'});
        this._icon = new St.Icon({gicon: this._icons.mixed, style_class: 'system-status-icon'});
        this._label = new St.Label({
            text: 'v6',
            style_class: 'ipv6-toggle-label',
            y_align: Clutter.ActorAlign.CENTER,
        });
        box.add_child(this._icon);
        box.add_child(this._label);
        this.add_child(box);

        // Menu (clique direito/meio)
        this._header = new PopupMenu.PopupMenuItem(STATE_TEXT.unknown, {reactive: false});
        this.menu.addMenuItem(this._header);
        this._details = new PopupMenu.PopupMenuSection();
        this.menu.addMenuItem(this._details);
        this.menu.addMenuItem(new PopupMenu.PopupSeparatorMenuItem());
        this._toggleItem = new PopupMenu.PopupSwitchMenuItem('IPv6', false);
        this._toggleItem.connect('toggled', (_item, on) => this._run(on ? 'enable' : 'disable'));
        this.menu.addMenuItem(this._toggleItem);
        this.menu.addAction('Atualizar', () => this._refresh());

        // Reage a mudanças do NetworkManager (troca de Wi-Fi, VPN, cabo...)
        this._nmSub = Gio.DBus.system.signal_subscribe(
            'org.freedesktop.NetworkManager', 'org.freedesktop.DBus.Properties',
            'PropertiesChanged', '/org/freedesktop/NetworkManager', null,
            Gio.DBusSignalFlags.NONE, () => this._scheduleEnforce());

        this._pollId = GLib.timeout_add_seconds(GLib.PRIORITY_DEFAULT, POLL_SECONDS, () => {
            this._refresh();
            return GLib.SOURCE_CONTINUE;
        });

        this._refresh();
    }

    vfunc_event(event) {
        // Um clique esquerdo alterna direto; os outros botões abrem o menu.
        if (event.type() === Clutter.EventType.BUTTON_PRESS &&
            event.get_button() === Clutter.BUTTON_PRIMARY) {
            this._run('toggle');
            return Clutter.EVENT_STOP;
        }
        return super.vfunc_event(event);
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

    async _run(arg) {
        if (this._busy)
            return;
        this._setBusy(true);
        try {
            const st = parseStatus(await this._exec(arg));
            this._update(st);
            if (st.warnings.length)
                Main.notify('IPv6 Toggle', st.warnings.join('\n'));
        } catch (e) {
            if (!e.matches?.(Gio.IOErrorEnum, Gio.IOErrorEnum.CANCELLED))
                Main.notify('IPv6 Toggle: erro', String(e.message ?? e));
        } finally {
            this._setBusy(false);
        }
    }

    async _refresh() {
        if (this._busy)
            return;
        try {
            this._update(parseStatus(await this._exec('status')));
        } catch (e) {
            if (!e.matches?.(Gio.IOErrorEnum, Gio.IOErrorEnum.CANCELLED))
                console.warn(`ipv6-toggle: ${e.message ?? e}`);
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

    _setBusy(busy) {
        this._busy = busy;
        if (busy)
            this.add_style_class_name('ipv6-toggle-busy');
        else
            this.remove_style_class_name('ipv6-toggle-busy');
    }

    _update(st) {
        const state = st.effective in STATE_TEXT ? st.effective : 'unknown';
        this._state = state;

        this.remove_style_class_name('ipv6-toggle-off');
        this.remove_style_class_name('ipv6-toggle-mixed');
        if (state === 'enabled') {
            this._icon.gicon = this._icons.on;
            this._label.text = 'v6';
        } else if (state === 'disabled') {
            this._icon.gicon = this._icons.off;
            this._label.text = 'v6 off';
            this.add_style_class_name('ipv6-toggle-off');
        } else {
            this._icon.gicon = this._icons.mixed;
            this._label.text = 'v6 ?';
            this.add_style_class_name('ipv6-toggle-mixed');
        }

        this._header.label.text = STATE_TEXT[state];
        this._toggleItem.setToggleState(state === 'enabled');

        this._details.removeAll();
        const add = text => {
            const item = new PopupMenu.PopupMenuItem(text, {reactive: false});
            item.label.add_style_class_name('ipv6-toggle-detail');
            this._details.addMenuItem(item);
        };
        for (const c of st.conns) {
            const k = c.kernel === '0' ? 'ativo' : c.kernel === '1' ? 'desativado' : '?';
            add(`${c.name} (${c.dev || '-'}): método ${c.method}, kernel ${k}${c.global ? ', com IP global' : ''}`);
        }
        for (const v of st.vpnifs)
            add(`Túnel ${v.dev}: IPv6 ${v.kernel === '0' ? 'ativo' : 'desativado'}`);
        add(`Modo: ${st.mode ?? '?'} (config ${st.backend ?? '?'}) · sysctl all=${st.kernel_all ?? '?'} · helper: ${st.helper === 'yes' ? 'sim' : 'não'}`);
        if (st.kernel_all === '1' && st.mode === 'nm')
            add('Atenção: IPv6 desligado no kernel via sysctl manual (volta no reboot).');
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
