export class ReconnectRecoveryUseCase {
    constructor(api, roomHub, paranoiaHub) {
        Object.assign(this, { api, roomHub, paranoiaHub });
    }

    async synchronize(roomId) {
        return Promise.all([this.api.getGameState(roomId), this.api.getPlayerSelfState(roomId)]);
    }
}