export function renderGameHistory(templates, history, participants, client) {
    const node = templates.node('tpl-endgame-stage-content');
    const people = new Map(participants.map(player => [Number(player.id), player.nickname || player.name || String(player.id)]));
    const read = (object, key) => object?.[key] ?? object?.[`${key[0].toUpperCase()}${key.slice(1)}`];
    const winner = read(history, 'winner');
    const winnerName = winner == null
        ? ''
        : typeof winner === 'string' && Number.isNaN(Number(winner))
            ? winner
            : client.enumName('Team', winner);
    node.querySelector('[data-bind="winner"]').textContent = winnerName ? `${window.Locales.t('winningTeam')}: ${window.Locales.t(`team_${winnerName}`)}` : '';
    const list = node.querySelector('[data-bind="history"]');
    const rounds = read(history, 'rounds') || history?.$values || [];
    for (const roundData of rounds) {
        const round = templates.node('tpl-history-round');
        const fiscalDay = read(roundData, 'fiscalDay');
        round.querySelector('[data-bind="round"]').textContent = `${window.Locales.t('round')} ${fiscalDay ?? ''}`;
        const events = round.querySelector('[data-bind="events"]');
        const addEvent = (key, values = {}) => {
            const event = templates.node('tpl-history-event');
            let description = window.Locales.t(key);
            for (const [name, value] of Object.entries(values)) description = description.replaceAll(`{${name}}`, value);
            event.querySelector('[data-bind="description"]').textContent = description;
            events.append(event);
        };
        const candidates = read(roundData, 'candidatesForFiring') || [];
        if (candidates.length) addEvent('historyCandidatesDetail', { players: candidates.map(id => people.get(Number(id)) || String(id)).join(', ') });
        for (const action of read(roundData, 'overtimeActions') || []) {
            const executorId = read(action, 'executor');
            const executorRole = read(action, 'executorRole');
            const executor = people.get(Number(executorId)) || String(executorId);
            const roleSignature = typeof executorRole === 'string' && Number.isNaN(Number(executorRole))
                ? client.enumValue('RoleSignature', executorRole)
                : executorRole;
            const roleName = client.role(roleSignature)?.name || '';
            const targets = (read(action, 'targets') || []).map(id => people.get(Number(id)) || String(id)).join(', ');
            addEvent('historyOvertimeAction', { executor, role: roleName, targets });
        }
        const firedPlayer = read(roundData, 'firedPlayer');
        if (firedPlayer != null) addEvent('historyDismissedDetail', { player: people.get(Number(firedPlayer)) || String(firedPlayer) });
        if (!events.children.length) addEvent('historyQuietRound');
        const outcome = firedPlayer == null ? window.Locales.t('historyNoDismissal') : window.Locales.t('historyDismissed');
        round.querySelector('[data-bind="round-outcome"]').textContent = outcome;
        list.append(round);
    }
    if (!list.children.length) {
        const empty = document.createElement('p');
        empty.className = 'history-empty';
        empty.textContent = window.Locales.t('noHistoryAvailable');
        list.append(empty);
    }
    return node;
}

export function renderMemoCards(templates, entries, privateMemos = false) {
    const fragment = document.createDocumentFragment();
    entries.filter(entry => Boolean(entry.private) === privateMemos).forEach(entry => {
        const memo = templates.node('tpl-info-memo');
        memo.querySelector('[data-bind="classification"]').textContent = window.Locales.t(privateMemos ? 'confidentialTag' : 'publicTag');
        memo.querySelector('[data-bind="message"]').textContent = entry.message || window.Locales.t(entry.info || 'noMorningNews');
        const target = memo.querySelector('[data-bind="target"]');
        target.textContent = entry.targetLabel ? `${window.Locales.t('memoTargetLabel')}: ${entry.targetLabel}` : '';
        target.classList.toggle('hidden', !entry.targetLabel);
        memo.querySelector('[data-bind="time"]').textContent = entry.timestamp || '';
        fragment.append(memo);
    });
    if (!fragment.childNodes.length) {
        const empty = document.createElement('p');
        empty.className = 'report-empty';
        empty.textContent = window.Locales.t(privateMemos ? 'noConfidentialReports' : 'noMorningNews');
        fragment.append(empty);
    }
    return fragment;
}