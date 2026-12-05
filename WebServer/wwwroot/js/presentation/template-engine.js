export class TemplateEngine {
  #templates = new Map();
  async load(url = '/template.html') {
    const response = await fetch(url);
    if (!response.ok) throw new Error('templateLoadFailed');
    const document = new DOMParser().parseFromString(await response.text(), 'text/html');
    for (const template of document.querySelectorAll('template[id]')) this.#templates.set(template.id, template);
  }
  clone(id) {
    const template = this.#templates.get(id);
    if (!template) throw new Error('templateNotFound');
    return template.content.cloneNode(true);
  }
  node(id) { return this.clone(id).firstElementChild; }
}