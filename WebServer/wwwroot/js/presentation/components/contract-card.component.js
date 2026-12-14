export function renderContractCard(templates, player, index, state, actions = {}) {
    const card = templates.node('tpl-player-contract-card');
    card.dataset.playerId = String(player.id);
    card.classList.toggle('is-director', Number(player.id) === Number(state.generalDirectorId));
    card.classList.toggle('is-fired', Boolean(player.isFired));
    card.classList.toggle('is-disconnected', player.isConnected === false);
    card.querySelector('[data-bind="employee-code"]').textContent = `EMP-${String(player.id)}`;
    card.querySelector('[data-bind="classification"]').textContent = window.Locales.t('contractClassification');
    card.querySelector('[data-bind="name"]').textContent = player.nickname ?? player.name ?? '';
    card.querySelector('[data-bind="connection"]').textContent = player.isReady ? window.Locales.t('statusReady') : window.Locales.t('statusPending');
    const status = card.querySelector('[data-bind="status"]');
    status.textContent = player.isFired ? window.Locales.t('dismissedStamp') : player.isReady ? window.Locales.t('statusReady') : window.Locales.t('statusPending');
    status.classList.toggle('is-ready', Boolean(player.isReady) && !player.isFired);
    status.classList.toggle('is-not-ready', !player.isReady && !player.isFired);
    card.classList.toggle('is-host', Boolean(player.isHost));
    card.querySelector('[data-bind="host-seal"]').classList.toggle('hidden', !player.isHost);
    card.querySelector('[data-bind="disconnected-seal"]').classList.toggle('hidden', player.isConnected !== false);
    const avatar = card.querySelector('[data-bind="avatar"]');
    avatar.src = player.avatarUrl || window.RolePortraits.url('GENERAL_DIRECTOR');
    card.querySelector('[data-action="kick"]').classList.toggle('hidden', !player.canKick);
    card.querySelector('[data-action="target"]').addEventListener('change', event => actions.target?.(player.id, event.target.checked));
    card.querySelector('[data-action="kick"]').addEventListener('click', () => actions.kick?.(player.id));
    return card;
}