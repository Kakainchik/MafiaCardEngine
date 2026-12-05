export class ProfileApiAdapter {
    constructor(api = window.API) {
        this.api = api;
    }

    get() {
        return this.api.getProfile();
    }

    async avatar(userId) {
        const response = await fetch(`/api/profile/avatar/${encodeURIComponent(userId)}`, { credentials: 'same-origin' });
        if (!response.ok || response.status === 204) return null;
        const blob = await response.blob();
        return blob.size ? URL.createObjectURL(blob) : null;
    }

    upload(file) {
        return this.api.uploadAvatar(file);
    }

    changeNickname(name) {
        return this.api.changeNickname(name);
    }
}