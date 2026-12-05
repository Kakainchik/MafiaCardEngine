export function renderRoleDictionary(templates, roles, onClose, onFilter, roleName = () => null) {
  const node = templates.node('tpl-role-dictionary-modal');
  const list = node.querySelector('[data-bind="role-list"]');
  const teams = new Map();
  roles.forEach(role => {
    if (!teams.has(role.team)) teams.set(role.team, []);
    teams.get(role.team).push(role);
  });
  teams.forEach((teamRoles, team) => {
    const section = templates.node('tpl-role-team-group');
    section.querySelector('[data-bind="team"]').textContent = window.Locales.t(`team_${team}`);
    const items = section.querySelector('[data-bind="team-roles"]');
    teamRoles.forEach(role => {
      const item = templates.node('tpl-role-dictionary-item');
      item.querySelector('[data-bind="title"]').textContent = role.name;
      item.querySelector('[data-bind="faction"]').textContent = role.faction || window.Locales.t(`team_${team}`);
      item.querySelector('[data-bind="description"]').textContent = role.description;
      item.querySelector('[data-bind="ability"]').textContent = role.ability;
      item.querySelector('[data-bind="tactic"]').textContent = role.tactic || '';
      item.querySelector('[data-bind="tactic-row"]').classList.toggle('hidden', !role.tactic);
      item.querySelector('[data-bind="portrait"]').src = window.RolePortraits.url(roleName(role.signature)) || window.RolePortraits.url('GENERAL_DIRECTOR');
      items.append(item);
    });
    list.append(section);
  });
  node.querySelector('[data-action="close-dictionary"]').addEventListener('click', onClose);
  node.querySelectorAll('[data-action="role-filter"]').forEach(button => button.addEventListener('click', () => onFilter(button.dataset.filter)));
  return node;
}