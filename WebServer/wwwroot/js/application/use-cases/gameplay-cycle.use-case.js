export class GameplayCycleUseCase {
    constructor(gateway) { this.gateway = gateway; this.self = null; }
    async verify(roomId) {
        const state = await this.gateway.selfState(roomId);
        const changed = JSON.stringify(this.self) !== JSON.stringify(state);
        this.self = state;
        return { state, changed };
    }
    state(roomId) { return this.gateway.gameState(roomId); }
    submit(roomId, actionType, data) { return this.gateway.action(roomId, actionType, data); }
}