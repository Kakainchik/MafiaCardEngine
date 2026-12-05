export function renderAuditLog(templates, entries) {
  const node = templates.node('tpl-audit-log');
  const host = node.querySelector('[data-bind="entries"]');
  entries.forEach(entry => {
    const item = templates.node('tpl-log-entry');
    item.querySelector('[data-bind="time"]').textContent = entry.timestamp || '';
    item.querySelector('[data-bind="message"]').textContent = entry.message || entry.text || '';
    host.append(item);
  });
  return node;
}