import { AuthGatewayPort } from '../../domain/ports/auth-gateway.port.js';

export class AuthApiAdapter extends AuthGatewayPort {
    constructor(api = window.API) {
        super();
        this.api = api;
    }
    get currentUser() {
        return this.api.user;
    }

    signIn(name, password) {
        return this.api.signIn(name, password);
    }

    signUp(name, password, code, nickname) {
        return this.api.signUp(name, password, code, nickname);
    }

    guest(name) {
        return this.api.guestLogin(name);
    }

    logout() {
        return this.api.signOut();
    }
}