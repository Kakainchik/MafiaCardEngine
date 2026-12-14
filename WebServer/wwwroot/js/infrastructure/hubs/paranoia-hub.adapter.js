import { ParanoiaHubPort } from '../../domain/ports/paranoia-hub.port.js';

export class ParanoiaHubAdapter extends ParanoiaHubPort {
    constructor(token) { super(); this.token = token; this.connection = null; }
    async connect(handlers = {}) {
        this.connection ??= new signalR.HubConnectionBuilder()
            .withUrl(`/hub/paranoia?accessToken=${encodeURIComponent(this.token)}`)
            .withAutomaticReconnect()
            .build();
        this.connection.serverTimeoutInMilliseconds = 60000;
        this.connection.onreconnected(() => handlers.reconnected?.());

        const events = {
            ParanoiaGameStarted: 'gameStarted',
            ParanoiaStageChanged: 'gameChanged',
            ParanoiaBoardDataReceived: 'boardChanged',
            ParanoiaReadinessChanged: 'readinessChanged',
            ParanoiaCandidateChanged: 'candidateChanged',
            ParanoiaCandidateElected: 'candidateElected',
            ParanoiaVetoUsed: 'vetoUsed',
            ParanoiaChatReceived: 'chatReceived',
            PublicNewsReceived: 'publicNews',
            PrivateMemosReceived: 'privateMemos',
            ParanoiaGameEnded: 'gameEnded',
            ParanoiaSettingsUpdated: 'settingsChanged'
        };

        for (const [event, key] of Object.entries(events)) {
            if (handlers[key]) this.connection.on(event, handlers[key]);
        }

        if (this.connection.state === 'Disconnected') await this.connection.start();
    }
    invoke(method, ...args) {
        return this.connection.invoke(method, ...args);
    }

    async close() {
        if (this.connection) {
            await this.connection.stop();
            this.connection = null;
        }
    }
}