import { HallGatewayPort } from '../../domain/ports/hall-gateway.port.js';

export class HallApiAdapter extends HallGatewayPort {
    constructor(api = window.API) { super(); this.api = api; }

    async rooms(pageIndex = 1) {
        const page = Math.max(1, Math.trunc(Number(pageIndex) || 1));
        if (page === 1) {
            try {
                return await this.api.request('/api/hall/1?onlyValid=true');
            } catch (error) {
                if (error.status !== 404) throw error;
            }
        }
        return this.api.getRooms(page + 1);
    }

    room(id) { return this.api.getHallRoom(id); }

    create(data) { return this.api.createRoom(data.title, data.description, data.maxSeats); }
}