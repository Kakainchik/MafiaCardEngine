import { ParanoiaGatewayPort } from '../../domain/ports/paranoia-gateway.port.js';

export class ParanoiaApiAdapter extends ParanoiaGatewayPort {
    constructor(api = window.API) {
        super(); this.api = api;
    }

    settings(id) {
        return this.api.getLobbySettings(id);
    }

    start(id) {
        return this.api.startParanoiaGame(id);
    }

    gameState(id) {
        return this.api.getGameState(id);
    }

    selfState(id) {
        return this.api.getPlayerSelfState(id);
    }

    action(id, actionType, data = {}) {
        return this.api.request(`/api/paranoia/room/${id}/action`, {
            method: 'POST',
            body: JSON.stringify({ actionType, ...data })
        });
    }

    metadata(role) {
        return this.api.getRoleMetadata(role);
    }
}