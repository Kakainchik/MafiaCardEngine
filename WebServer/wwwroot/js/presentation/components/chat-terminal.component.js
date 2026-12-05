export function renderChatTerminal(templates, channels, messages, activeScope, actions) {
  const node = templates.node('tpl-chat-terminal');
  const tabs = node.querySelector('[data-bind="channels"]');
  channels.forEach(channel => {
    const button = templates.node('tpl-chat-tab');
    button.textContent = window.Locales.t(`chatScope_${channel.name}`);
    button.classList.toggle('active', Number(channel.scope) === Number(activeScope));
    button.disabled = !channel.enabled;
    button.addEventListener('click', () => actions.select(channel.scope));
    tabs.append(button);
  });
  const feed = node.querySelector('[data-bind="feed"]');
  const visibleMessages = messages.filter(message => Number(message.scope) === Number(activeScope));
  visibleMessages.forEach(message => {
    const item = templates.node('tpl-chat-message');
    item.querySelector('[data-bind="sender"]').textContent = message.senderName || '';
    item.querySelector('[data-bind="message"]').textContent = message.message || '';
    item.querySelector('[data-bind="time"]').textContent = message.timestamp || '';
    feed.append(item);
  });
  if (!visibleMessages.length) {
    const empty = document.createElement('p');
    empty.className = 'chat-empty';
    empty.textContent = window.Locales.t('noMessagesYet');
    feed.append(empty);
  }
  feed.scrollTop = feed.scrollHeight;
  const activeChannel = channels.find(channel => Number(channel.scope) === Number(activeScope));
  const form = node.querySelector('[data-bind="chat-form"]');
  const input = form.elements.message;
  const canWrite = Boolean(activeChannel?.enabled && !activeChannel.readOnly);
  input.disabled = !canWrite;
  form.querySelector('button').disabled = !canWrite;
  if (!canWrite) input.placeholder = window.Locales.t(activeChannel?.readOnly ? 'lockedChannel' : 'lockedChannel');
  form.addEventListener('submit', event => {
    event.preventDefault();
    if (!canWrite) return;
    actions.send(new FormData(event.currentTarget).get('message'));
    event.currentTarget.reset();
  });
  return node;
}