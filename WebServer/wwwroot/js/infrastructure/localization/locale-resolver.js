export class LocaleResolver {
    constructor(locales = window.Locales) {
        this.locales = locales;
    }

    t(key, params = {}) {
        return Object.entries(params)
            .reduce((text, [name, value]) => text.replaceAll(`{${name}}`, String(value)), this.locales.t(key));
    }

    apply(root = document) {
        root.querySelectorAll('[data-i18n]').forEach(node => { node.textContent = this.t(node.dataset.i18n); });
        root.querySelectorAll('[data-i18n-placeholder]').forEach(node => { node.placeholder = this.t(node.dataset.i18nPlaceholder); });
        root.querySelectorAll('[data-i18n-title]').forEach(node => { node.title = this.t(node.dataset.i18nTitle); });
    }
}