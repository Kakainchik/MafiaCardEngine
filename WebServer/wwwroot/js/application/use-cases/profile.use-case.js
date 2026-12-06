export class ProfileUseCase {
    constructor(profile) {
        this.profile = profile;
    }

    inspect() {
        return this.profile.get();
    }

    avatar(userId) {
        return this.profile.avatar(userId);
    }

    upload(file) {
        return this.profile.upload(file);
    }
}