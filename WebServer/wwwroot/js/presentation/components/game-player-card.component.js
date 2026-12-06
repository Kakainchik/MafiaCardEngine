export function renderGamePlayerCard(templates, player, actions = {}) {
    const card = templates.node('tpl-game-player-card');
    card.classList.toggle('is-self', Boolean(player.isSelf));
    card.classList.toggle('is-fired', Boolean(player.isFired));
    card.classList.toggle('is-director', Boolean(player.isDirector));
    card.classList.toggle('is-host', Boolean(player.isHost));
    card.querySelector('[data-bind="name"]').textContent = player.nickname ?? player.name ?? '';
    const avatar = card.querySelector('[data-bind="avatar"]');
    avatar.src = player.avatarUrl || window.RolePortraits.url('GENERAL_DIRECTOR');
    avatar.alt = player.nickname ?? player.name ?? '';
    avatar.addEventListener('error', () => { avatar.src = window.RolePortraits.url('GENERAL_DIRECTOR'); }, { once: true });
    card.querySelector('[data-bind="host-seal"]').classList.toggle('hidden', !player.isHost);
    card.querySelector('[data-bind="self-seal"]').classList.toggle('hidden', !player.isSelf);
    card.querySelector('[data-bind="fired-seal"]').classList.toggle('hidden', !player.isFired);
    const tokenBadge = card.querySelector('[data-bind="tokens-badge"]');
    tokenBadge.classList.toggle('hidden', player.tokens == null);
    card.querySelector('[data-bind="tokens-count"]').textContent = player.tokens == null ? '' : String(player.tokens);
    const roleBadge = card.querySelector('[data-bind="role-signature"]');
    roleBadge.textContent = player.roleLabel || '';
    roleBadge.classList.toggle('hidden', !player.roleLabel);
    const targetControl = card.querySelector('[data-bind="target-control"]');
    targetControl.classList.toggle('hidden', !player.canTarget);
    const target = card.querySelector('[data-action="target"]');
    target.checked = Boolean(player.selected);
    target.disabled = !player.canTarget;
    target.addEventListener('change', event => actions.target?.(player.id, event.currentTarget.checked));
    return card;
}