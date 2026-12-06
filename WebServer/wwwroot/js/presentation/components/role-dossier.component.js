export function renderRoleDossier(templates, role, roleKey) {
  const node = templates.node('tpl-role-dossier-card');
  node.querySelector('[data-bind="title"]').textContent = role.name;
  node.querySelector('[data-bind="faction"]').textContent = role.faction || '';
  node.querySelector('[data-bind="description"]').textContent = role.description;
  node.querySelector('[data-bind="ability"]').textContent = role.ability;
  node.querySelector('[data-bind="tactic"]').textContent = role.tactic;
  const portrait = node.querySelector('[data-bind="portrait"]');
  portrait.src = window.RolePortraits.url(roleKey) || window.RolePortraits.url('GENERAL_DIRECTOR');
  return node;
}