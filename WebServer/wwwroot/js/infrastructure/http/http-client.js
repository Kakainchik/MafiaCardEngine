export class HttpClient {
    constructor(storage, locales = window.Locales) { this.storage = storage; this.locales = locales; }
    async request(path, options = {}) {
        const headers = new Headers(options.headers || {});
        headers.set('Accept-Language', this.locales.culture);

        if (this.storage.accessToken) {
            headers.set('Authorization', `Bearer ${this.storage.accessToken}`);
        }

        if (options.body && typeof options.body === 'object' && !(options.body instanceof FormData)) {
            headers.set('Content-Type', 'application/json'); options = { ...options, body: JSON.stringify(options.body) };
        }

        const response = await fetch(path, { ...options, headers, credentials: 'same-origin' });
        const payload = await response.text();

        let body;
        try {
            body = payload ? JSON.parse(payload) : null;
        } catch {
            body = payload;
        }

        if (!response.ok) {
            throw Object.assign(new Error(body?.error || body?.message || `http.${response.status}`), { status: response.status, body });
        }
        return body;
    }
}