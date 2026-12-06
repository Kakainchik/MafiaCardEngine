export class AuthUseCase {
    constructor(auth) {
        this.auth = auth;
    }

    login(name, password) {
        return this.auth.signIn(name, password);
    }

    register(name, password, code, nickname) {
        return this.auth.signUp(name, password, code, nickname);
    }

    guest(name) {
        return this.auth.guest(name);
    }

    logout() {
        return this.auth.logout();
    }
}