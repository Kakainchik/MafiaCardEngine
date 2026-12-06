export class RoleDictionaryUseCase {
    constructor(metadataRegistry) {
        this.registry = metadataRegistry;
    }

    all() {
        return this.registry.roles();
    }

    forSession(signatures) {
        const permitted = new Set((signatures || []).map(Number));
        return this.all().filter(role => permitted.has(Number(role.signature)));
    }
}