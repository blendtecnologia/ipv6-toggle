// Testes do mapeamento estado → texto (ui.js). Rodam com: node --test tests/ui.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import * as UI from '../ipv6-toggle@blendtecnologia.com.br/ui.js';

const TECH = /\b(method|disabled|auto|nmcli|sysctl|hybrid|kernel|enabled|mixed)\b/i;

test('estados principais têm título e explicação em português, sem termos técnicos', () => {
    assert.equal(UI.stateInfo('enabled').explanation, 'Ligado: sua conexão usa IPv4 e IPv6');
    assert.equal(UI.stateInfo('disabled').explanation, 'Desligado: só IPv4. Útil com VPN para evitar vazamentos');
    assert.equal(UI.stateInfo('mixed').explanation, 'Parcial: desligado em algumas redes');
    for (const s of ['enabled', 'disabled', 'mixed', 'unknown']) {
        const i = UI.stateInfo(s);
        assert.doesNotMatch(i.title, TECH);
        assert.doesNotMatch(i.explanation, TECH);
    }
});

test('estado desconhecido ou inválido cai em unknown', () => {
    assert.equal(UI.stateInfo(undefined), UI.STATES.unknown);
    assert.equal(UI.stateInfo('xyz'), UI.STATES.unknown);
    assert.equal(UI.stateInfo('__proto__').title, 'IPv6');
});

test('interruptor: ligado e parcial aparecem ligados; desligado e desconhecido, desligados', () => {
    assert.equal(UI.stateInfo('enabled').switchOn, true);
    assert.equal(UI.stateInfo('mixed').switchOn, true);
    assert.equal(UI.stateInfo('disabled').switchOn, false);
    assert.equal(UI.stateInfo('unknown').switchOn, false);
});

test('painel: só o ícone, um por estado, sem texto', () => {
    const states = ['enabled', 'disabled', 'mixed', 'unknown'];
    assert.deepEqual(states.map(s => UI.stateInfo(s).icon), ['on', 'off', 'mixed', 'unknown']);
    for (const s of states)
        assert.equal(UI.stateInfo(s).panelLabel, undefined);
    const dir = new URL('../ipv6-toggle@blendtecnologia.com.br/icons/', import.meta.url);
    for (const s of states) {
        const svg = readFileSync(new URL(`ipv6-${UI.stateInfo(s).icon}.svg`, dir), 'utf8');
        assert.match(svg, /fill-rule="evenodd"/);
        assert.doesNotMatch(svg, /<text/);   // texto em contornos: não depende de fonte instalada
        assert.equal(/stroke="#DC2626"/.test(svg), s === 'disabled');   // risco vermelho só no desligado
    }
});

test('parseStatus lê conexões, túneis e avisos', () => {
    const st = UI.parseStatus([
        'backend=auto', 'mode=nm', 'kernel_all=0', 'kernel_default=0', 'helper=no',
        'conn=9f13|802-11-wireless|wlp0s20f3|disabled|1|0|Sangel 5G',
        'conn=aa|802-3-ethernet|enp0s31f6|auto|0|1|Wired connection 1',
        'conn=bb|vpn||auto|0|0|Nome|com|barra',
        'vpnif=fctvpn0|1', 'warning=falha ao alterar \'X\' (permissão do NetworkManager?)', 'effective=mixed', 'lixo sem igual',
    ].join('\n'));
    assert.equal(st.mode, 'nm');
    assert.equal(st.effective, 'mixed');
    assert.equal(st.conns.length, 3);
    assert.equal(st.conns[0].name, 'Sangel 5G');
    assert.equal(st.conns[1].global, true);
    assert.equal(st.conns[2].name, 'Nome|com|barra');
    assert.deepEqual(st.vpnifs, [{dev: 'fctvpn0', kernel: '1'}]);
    assert.equal(st.warnings.length, 1);
    assert.deepEqual(UI.parseStatus('').conns, []);
    assert.deepEqual(UI.parseStatus(null).conns, []);
});

test('"Suas redes": nome amigável + estado', () => {
    const wifi = UI.networkRow({type: '802-11-wireless', dev: 'wlp0s20f3', method: 'disabled', kernel: '1', name: 'Sangel 5G'});
    assert.equal(wifi.text, 'Wi-Fi · Sangel 5G: Desligado');
    assert.equal(wifi.icon, 'network-wireless-symbolic');

    assert.equal(UI.networkRow({type: '802-3-ethernet', method: 'auto', kernel: '0', name: 'Wired connection 1'}).text, 'Cabo de rede: Ligado');
    assert.equal(UI.networkRow({type: '802-3-ethernet', method: 'auto', kernel: '0', name: 'Conexão cabeada 1'}).text, 'Cabo de rede: Ligado');
    assert.equal(UI.networkRow({type: '802-3-ethernet', method: 'auto', kernel: '0', name: 'Escritório'}).text, 'Cabo de rede · Escritório: Ligado');
    assert.equal(UI.networkRow({type: 'gsm', method: 'auto', kernel: '0', name: 'Claro'}).label, 'Rede celular · Claro');
    assert.equal(UI.networkRow({type: 'wireguard', method: 'auto', kernel: '0', name: 'wg0'}).label, 'VPN · wg0');
    assert.equal(UI.networkRow({type: 'xyz', method: 'auto', kernel: '?', name: ''}).text, 'Rede: Desconhecido');
    assert.equal(UI.networkRow({type: '802-11-wireless', method: 'manual', kernel: '0', name: 'Casa'}).state, 'Ligado (configuração fixa)');
    // método já disabled mas kernel ainda 0 (antes do reapply) conta como desligado
    assert.equal(UI.networkRow({type: '802-11-wireless', method: 'disabled', kernel: '0', name: 'Casa'}).state, 'Desligado');
});

test('túneis de VPN e lista combinada', () => {
    assert.equal(UI.tunnelRow({dev: 'fctvpn0', kernel: '1'}).text, 'Túnel da VPN (fctvpn0): Desligado');
    const rows = UI.networkRows({conns: [{type: '802-11-wireless', method: 'auto', kernel: '0', name: 'A'}], vpnifs: [{dev: 'ppp0', kernel: '0'}]});
    assert.deepEqual(rows.map(r => r.text), ['Wi-Fi · A: Ligado', 'Túnel da VPN (ppp0): Ligado']);
    assert.deepEqual(UI.networkRows({}), []);
});

test('nenhum texto da vista principal usa termos técnicos', () => {
    const rows = UI.networkRows({
        conns: [
            {type: '802-11-wireless', method: 'disabled', kernel: '1', name: 'Sangel 5G'},
            {type: '802-3-ethernet', method: 'auto', kernel: '0', name: 'Wired connection 1'},
        ],
        vpnifs: [{dev: 'tun0', kernel: '1'}],
    });
    for (const r of rows)
        assert.doesNotMatch(`${r.label} ${r.state}`, TECH);
    for (const t of [UI.TEXT.networksTitle, UI.TEXT.noNetworks, UI.TEXT.detailsTitle, UI.TEXT.switchLabel])
        assert.doesNotMatch(t, TECH);
});

test('detalhes técnicos mostram os valores crus', () => {
    const lines = UI.technicalLines({
        mode: 'hybrid', backend: 'auto', effective: 'disabled', desired: 'disabled', kernel_all: '1', kernel_default: '1', helper: 'yes',
        conns: [{name: 'Sangel 5G', dev: 'wlp0s20f3', type: '802-11-wireless', method: 'disabled', kernel: '1', global: false}],
        vpnifs: [{dev: 'fctvpn0', kernel: '1'}], pending_restore: '1', warnings: ['x'],
    }, 'boom');
    const all = lines.join('\n');
    assert.match(all, /modo: hybrid \(config BACKEND=auto\)/);
    assert.match(all, /kernel: all=1 default=1/);
    assert.match(all, /auxiliar de kernel: instalado/);
    assert.match(all, /Sangel 5G \(wlp0s20f3, 802-11-wireless\): method=disabled disable_ipv6=1/);
    assert.match(all, /túnel fctvpn0: disable_ipv6=1/);
    assert.match(all, /último erro: boom/);
    assert.match(UI.technicalLines({}).join('\n'), /modo: \?/);
});

test('avisos do backend viram frases simples', () => {
    assert.equal(UI.friendlyWarning("conexão 'Casa' usa ipv6.method=manual; não alterada (endereços fixos)"),
        'A rede “Casa” tem IPv6 com configuração fixa e não foi alterada.');
    assert.equal(UI.friendlyWarning("falha ao alterar 'Sangel 5G' (permissão do NetworkManager?)"),
        'Não foi possível mudar a rede “Sangel 5G”. Tente de novo ou veja os detalhes técnicos.');
    assert.match(UI.friendlyWarning("falha ao restaurar 'X' para auto"), /religar o IPv6 na rede “X”/);
    assert.match(UI.friendlyWarning('não foi possível reaplicar em wlp0s20f3 sem reconectar; vale na próxima conexão'), /próxima vez/);
    assert.equal(UI.friendlyWarning("net.ipv6.conf.all.disable_ipv6=1 foi definido via sysctl (manual); isso só volta com reboot"), UI.TEXT.manualSysctl);
    assert.match(UI.friendlyWarning('backend sysctl escolhido mas o helper não está instalado (/x)'), /auxiliar de kernel/);
    assert.match(UI.friendlyWarning('pkexec /x disable falhou'), /auxiliar do sistema/);
    assert.match(UI.friendlyWarning('???'), /detalhes técnicos/);
    for (const w of ["conexão 'A' usa ipv6.method=manual", 'pkexec x falhou', 'helper sysctl falhou', 'qualquer coisa'])
        assert.doesNotMatch(UI.friendlyWarning(w), TECH);
    assert.equal(UI.friendlyWarnings(['pkexec a falhou', 'helper sysctl falhou']).length, 1);
    assert.deepEqual(UI.friendlyWarnings(undefined), []);
});

test('mensagens de erro por ação', () => {
    const off = 'Não foi possível desligar o IPv6. Tente de novo ou veja os detalhes técnicos.';
    const on = 'Não foi possível ligar o IPv6. Tente de novo ou veja os detalhes técnicos.';
    assert.equal(UI.errorMessage('disable', 'enabled'), off);
    assert.equal(UI.errorMessage('enable', 'disabled'), on);
    assert.equal(UI.errorMessage('toggle', 'enabled'), off);
    assert.equal(UI.errorMessage('toggle', 'mixed'), off);
    assert.equal(UI.errorMessage('toggle', 'disabled'), on);
});

test('acessibilidade e mensagens de conclusão', () => {
    assert.match(UI.accessibleName('disabled'), /^IPv6 desligado\./);
    assert.match(UI.doneMessage('mixed'), /parte das redes/);
    assert.match(UI.doneMessage('disabled'), /só IPv4/);
});

test('detalhes técnicos: versão e autor vêm do metadata.json e levam ao site', () => {
    const meta = JSON.parse(readFileSync(new URL('../ipv6-toggle@blendtecnologia.com.br/metadata.json', import.meta.url), 'utf8'));
    const items = UI.aboutItems(meta);
    assert.deepEqual(items.map(i => i.text), [`Versão: ${meta['version-name']}`, 'Autor: Blend Tecnologia']);
    for (const i of items)
        assert.equal(i.url, 'https://blendtecnologia.com.br');
    assert.equal(UI.aboutItems({'version-name': '9.8.7', author: 'X', 'author-url': 'https://x'})[0].text, 'Versão: 9.8.7');
    assert.equal(UI.aboutItems({version: 3, author: 'X'})[0].text, 'Versão: 3');
});

test('link-local aparece como desligado, em português simples', () => {
    const row = UI.networkRow({type: '802-11-wireless', name: 'Casa', method: 'link-local', kernel: '0'});
    assert.equal(row.state, 'Desligado (somente rede local)');
    const lines = UI.technicalLines({conns: [{name: 'Casa', dev: 'wlp1', type: '802-11-wireless', method: 'link-local', kernel: '0'}]});
    assert.ok(lines.some(l => l.includes('method=link-local (somente rede local)')));
});
