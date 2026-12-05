export class HallUseCase {
    constructor(gateway) { this.gateway = gateway; }

    discover(page = 1) { return this.gateway.rooms(page); }

    room(id) { return this.gateway.room(id); }

    create(data) { return this.gateway.create(data); }
}