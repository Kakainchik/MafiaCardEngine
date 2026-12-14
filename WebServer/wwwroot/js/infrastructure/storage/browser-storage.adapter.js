import { StoragePort } from '../../domain/ports/storage.port.js';

export class BrowserStorageAdapter extends StoragePort {
    get accessToken() {
        return localStorage.getItem('jwt');
    }
    set accessToken(value) {
        value ? localStorage.setItem('jwt', value) : localStorage.removeItem('jwt');
    }

    get refreshToken() {
        return sessionStorage.getItem('refreshToken');
    }
    set refreshToken(value) {
        value ? sessionStorage.setItem('refreshToken', value) : sessionStorage.removeItem('refreshToken');
    }

    get activeRoomId() {
        return sessionStorage.getItem('activeRoomId');
    }
    set activeRoomId(value) {
        value ? sessionStorage.setItem('activeRoomId', String(value)) : sessionStorage.removeItem('activeRoomId');
    }

    get language() {
        return localStorage.getItem('paranoia_lang');
    }
    set language(value) {
        value ? localStorage.setItem('paranoia_lang', value) : localStorage.removeItem('paranoia_lang');
    }

    clearTokens() { this.accessToken = null; this.refreshToken = null; }
}