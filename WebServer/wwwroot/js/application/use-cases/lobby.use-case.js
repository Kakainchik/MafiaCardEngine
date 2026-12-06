export class LobbyUseCase {
    constructor(gateway) { this.gateway = gateway; }
    settings(roomId) { return this.gateway.settings(roomId); }
    ready(roomHub, roomId) { return roomHub.invoke('ToggleReady', roomId); }
}