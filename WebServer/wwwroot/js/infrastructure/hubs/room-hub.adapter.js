import { RoomHubPort } from '../../domain/ports/room-hub.port.js';

export class RoomHubAdapter extends RoomHubPort {
    constructor(token) {
        super();
        this.token = token;
        this.connection = null;
        this.roomId = null;
        this.handlers = null;
    }

    async connect(roomId, handlers = {}) {
        this.roomId = roomId;
        this.handlers = handlers;
        this.connection ??= new signalR.HubConnectionBuilder()
            .withUrl(`/hub/room?accessToken=${encodeURIComponent(this.token)}`)
            .withAutomaticReconnect()
            .build();
        this.connection.serverTimeoutInMilliseconds = 60000;
        if (!this.reconnectHandlerRegistered) {
            this.reconnectHandlerRegistered = true;
            this.connection.onreconnected(async () => {
                try {
                    const joined = await this.connection.invoke('JoinRoom', this.roomId);
                    this.handlers?.reconnected?.(joined);
                } catch (error) {
                    this.handlers?.reconnectFailed?.(error);
                }
            });
        }

        const events = { 
            RoomPlayerConnected: 'playerConnected',
            RoomPlayerDisconnected: 'playerDisconnected',
            RoomPlayerKicked: 'playerKicked',
            RoomReadyUpdated: 'readyUpdated',
            RoomClosed: 'closed'
        };

        for (const [event, key] of Object.entries(events)) {
            if (handlers[key]) this.connection.on(event, handlers[key]);
        }

        if (this.connection.state === 'Disconnected') await this.connection.start();
        return this.connection.invoke('JoinRoom', roomId);
    }
    invoke(method, ...args) { return this.connection.invoke(method, ...args); }
    async close() { if (this.connection) await this.connection.stop(); this.connection = null; this.roomId = null; this.handlers = null; this.reconnectHandlerRegistered = false; }
}