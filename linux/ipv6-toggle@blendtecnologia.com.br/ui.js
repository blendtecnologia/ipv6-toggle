// IPv6 Toggle — textos e mapeamentos da interface (módulo puro, sem gi://, testável com node).
// SPDX-License-Identifier: GPL-2.0-or-later
// Copyright (C) 2026 Samuel Edson / Blend Tecnologia
//
// Todo texto que o usuário vê fica aqui. A vista principal não usa termos técnicos
// (method, disabled, auto, nmcli, sysctl, hybrid); esses só aparecem em "Detalhes técnicos".

export const TEXT = {
    appName: 'IPv6',
    switchLabel: 'IPv6',
    networksTitle: 'Suas redes',
    noNetworks: 'Nenhuma rede conectada',
    detailsTitle: 'Detalhes técnicos',
    openLog: 'Abrir log',
    refresh: 'Atualizar',
    busy: 'Aguarde…',
    on: 'Ligado',
    off: 'Desligado',
    unknownShort: 'Desconhecido',
    fixedSuffix: ' (configuração fixa)',
    localOnlySuffix: ' (somente rede local)',
    logMissing: 'Ainda não há log. Ele é criado na primeira vez que o IPv6 é ligado ou desligado.',
    logOpenFailed: 'Não foi possível abrir o log.',
    versionLabel: 'Versão',
    authorLabel: 'Autor',
    siteOpenFailed: 'Não foi possível abrir o site.',
    manualSysctl: 'O IPv6 foi desligado manualmente no sistema e só volta depois de reiniciar o computador.',
};

export const STATES = {
    enabled: {
        title: 'IPv6 ligado',
        explanation: 'Ligado: sua conexão usa IPv4 e IPv6',
        icon: 'on',
        styleClass: 'ipv6-toggle-on',
        switchOn: true,
    },
    disabled: {
        title: 'IPv6 desligado',
        explanation: 'Desligado: só IPv4. Útil com VPN para evitar vazamentos',
        icon: 'off',
        styleClass: 'ipv6-toggle-off',
        switchOn: false,
    },
    mixed: {
        title: 'IPv6 parcial',
        explanation: 'Parcial: desligado em algumas redes',
        icon: 'mixed',
        styleClass: 'ipv6-toggle-mixed',
        // ainda há IPv6 ativo em parte das redes: o interruptor aparece ligado e, ao virar, desliga tudo
        switchOn: true,
    },
    unknown: {
        title: 'IPv6',
        explanation: 'Não foi possível ler o estado. Veja os detalhes técnicos.',
        icon: 'unknown',
        styleClass: 'ipv6-toggle-mixed',
        switchOn: false,
    },
};

/** Linhas chave=valor do `bin/ipv6-toggle status` → objeto. */
export function parseStatus(text) {
    const st = {conns: [], vpnifs: [], warnings: []};
    for (const line of String(text ?? '').split('\n')) {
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

export function stateInfo(effective) {
    return Object.hasOwn(STATES, effective) ? STATES[effective] : STATES.unknown;
}

const TYPES = {
    '802-11-wireless': {kind: 'Wi-Fi', icon: 'network-wireless-symbolic'},
    '802-3-ethernet': {kind: 'Cabo de rede', icon: 'network-wired-symbolic'},
    'gsm': {kind: 'Rede celular', icon: 'network-cellular-symbolic'},
    'cdma': {kind: 'Rede celular', icon: 'network-cellular-symbolic'},
    'bluetooth': {kind: 'Bluetooth', icon: 'bluetooth-active-symbolic'},
    'vpn': {kind: 'VPN', icon: 'network-vpn-symbolic'},
    'wireguard': {kind: 'VPN', icon: 'network-vpn-symbolic'},
    'pppoe': {kind: 'Internet (PPPoE)', icon: 'network-wired-symbolic'},
};

// Nomes automáticos do NetworkManager que não dizem nada ao usuário ("Wired connection 1"...)
const GENERIC_NAME = /^(wired connection|conex[aã]o cabeada|ethernet|netplan-|bluetooth|gsm|vpn)\b/i;

function connState(c) {
    if (c.kernel === '1' || c.method === 'disabled')
        return TEXT.off;
    if (c.method === 'link-local')   // só endereço fe80: sem IPv6 de internet
        return TEXT.off + TEXT.localOnlySuffix;
    if (c.kernel === '0')
        return TEXT.on;
    return TEXT.unknownShort;
}

/** Uma linha da seção "Suas redes". */
export function networkRow(c) {
    const t = TYPES[c.type] ?? {kind: 'Rede', icon: 'network-workgroup-symbolic'};
    const name = (c.name ?? '').trim();
    const label = name && !GENERIC_NAME.test(name) ? `${t.kind} · ${name}` : t.kind;
    let state = connState(c);
    if (state === TEXT.on && (c.method === 'manual' || c.method === 'shared'))
        state += TEXT.fixedSuffix;
    return {label, state, icon: t.icon, text: `${label}: ${state}`};
}

/** Túnel de VPN fora do NetworkManager (FortiClient etc.). */
export function tunnelRow(v) {
    const state = v.kernel === '1' ? TEXT.off : v.kernel === '0' ? TEXT.on : TEXT.unknownShort;
    const label = `Túnel da VPN (${v.dev})`;
    return {label, state, icon: 'network-vpn-symbolic', text: `${label}: ${state}`};
}

export function networkRows(st) {
    return [...(st.conns ?? []).map(networkRow), ...(st.vpnifs ?? []).map(tunnelRow)];
}

/** Valores crus, só para o submenu "Detalhes técnicos". */
export function technicalLines(st, lastError = null) {
    const lines = [];
    lines.push(`modo: ${st.mode ?? '?'} (config BACKEND=${st.backend ?? '?'})`);
    lines.push(`estado: ${st.effective ?? '?'} · desejado: ${st.desired ?? '?'}`);
    lines.push(`kernel: all=${st.kernel_all ?? '?'} default=${st.kernel_default ?? '?'} (disable_ipv6)`);
    lines.push(`auxiliar de kernel: ${st.helper === 'yes' ? 'instalado' : 'não instalado'}`);
    for (const c of st.conns ?? [])
        lines.push(`${c.name} (${c.dev || '-'}, ${c.type}): method=${c.method}${c.method === 'link-local' ? ' (somente rede local)' : ''} disable_ipv6=${c.kernel}${c.global ? ' · IP global' : ''}`);
    for (const v of st.vpnifs ?? [])
        lines.push(`túnel ${v.dev}: disable_ipv6=${v.kernel}`);
    if (st.pending_restore !== undefined)
        lines.push(`métodos guardados para restaurar: ${st.pending_restore}`);
    for (const w of st.warnings ?? [])
        lines.push(`aviso: ${w}`);
    if (lastError)
        lines.push(`último erro: ${lastError}`);
    return lines;
}

const quoted = s => `“${s}”`;

/** Avisos do backend → frase simples. */
export function friendlyWarning(raw) {
    const w = String(raw ?? '');
    let m;
    if ((m = w.match(/^conexão '(.*)' usa ipv6\.method=/)))
        return `A rede ${quoted(m[1])} tem IPv6 com configuração fixa e não foi alterada.`;
    if ((m = w.match(/^falha ao alterar '(.*)'/)))
        return `Não foi possível mudar a rede ${quoted(m[1])}. Tente de novo ou veja os detalhes técnicos.`;
    if ((m = w.match(/^falha ao restaurar '(.*)'/)))
        return `Não foi possível religar o IPv6 na rede ${quoted(m[1])}. Tente de novo ou veja os detalhes técnicos.`;
    if (/^não foi possível reaplicar/.test(w))
        return 'A mudança vale na próxima vez que você se conectar. Para aplicar agora, desconecte e conecte a rede.';
    if (/disable_ipv6=1 foi definido via sysctl/.test(w))
        return TEXT.manualSysctl;
    if (/helper não está instalado/.test(w))
        return 'O modo escolhido precisa do auxiliar de kernel, que não está instalado.';
    if (/helper|pkexec/.test(w))
        return 'O auxiliar do sistema não respondeu. Tente de novo ou veja os detalhes técnicos.';
    return 'Algo não saiu como esperado. Veja os detalhes técnicos.';
}

/** Avisos sem repetição, em português simples. */
export function friendlyWarnings(list) {
    return [...new Set((list ?? []).map(friendlyWarning))];
}

/** Mensagem de erro de uma ação ('enable' | 'disable' | 'toggle'), dado o estado antes do clique. */
export function errorMessage(action, previousEffective) {
    let turningOn = action === 'enable';
    if (action === 'toggle')
        turningOn = previousEffective === 'disabled';
    return turningOn
        ? 'Não foi possível ligar o IPv6. Tente de novo ou veja os detalhes técnicos.'
        : 'Não foi possível desligar o IPv6. Tente de novo ou veja os detalhes técnicos.';
}

/** Mensagem de sucesso curta para a notificação. */
export function doneMessage(effective) {
    return effective === 'disabled' ? 'IPv6 desligado. Sua conexão usa só IPv4.'
        : effective === 'enabled' ? 'IPv6 ligado.'
        : effective === 'mixed' ? 'IPv6 desligado só em parte das redes. Veja "Suas redes".'
        : 'Não foi possível confirmar o estado do IPv6.';
}

/** Nome acessível do botão no painel (leitores de tela). */
export function accessibleName(effective) {
    return `${stateInfo(effective).title}. Clique para alternar; clique direito para mais opções.`;
}

/**
 * Fim do submenu "Detalhes técnicos": versão e autor, ambos levando ao site do autor.
 * Tudo vem do metadata.json (version-name, author, author-url), nada fixo no código.
 */
export function aboutItems(metadata = {}) {
    const version = metadata['version-name'] ?? (metadata.version !== undefined ? String(metadata.version) : '?');
    const url = metadata['author-url'] ?? metadata.url ?? null;
    return [
        {text: `${TEXT.versionLabel}: ${version}`, url},
        {text: `${TEXT.authorLabel}: ${metadata.author ?? '?'}`, url},
    ];
}
