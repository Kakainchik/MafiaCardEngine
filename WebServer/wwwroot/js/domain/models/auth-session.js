export class AuthSession {
    constructor({ accessToken = null, user = null } = {}) {
        this.accessToken = accessToken; this.user = user; Object.freeze(this);
    }

    get authenticated() {
        return Boolean(this.accessToken);
    }
}