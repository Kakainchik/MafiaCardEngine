export function renderDirectorBoard(templates, board, isDirector, actions, players = []) {
  const node = templates.node('tpl-director-board-panel');
  node.querySelector('[data-bind="notice"]').textContent = board.candidates?.length ? '' : window.Locales.t('noCandidatesText');
  node.querySelector('[data-bind="candidates"]').textContent = (board.candidates || []).map(id => players.find(player => Number(player.id) === Number(id))?.nickname || String(id)).join(', ');
  node.querySelector('[data-bind="veto-left"]').textContent = `${window.Locales.t('remainingVetoes')}: ${Number(board.vetoLeft || 0)}`;
  const veto = node.querySelector('[data-action="veto"]');
  const skip = node.querySelector('[data-action="skip"]');
  const fire = node.querySelector('[data-action="fire"]');
  veto.disabled = !isDirector || Number(board.vetoLeft) < 1;
  skip.disabled = !isDirector || !board.canSkip;
  fire.disabled = !isDirector;
  veto.addEventListener('change', event => actions.veto?.(event.target.checked));
  skip.addEventListener('click', actions.skip);
  fire.addEventListener('click', actions.fire);
  return node;
}