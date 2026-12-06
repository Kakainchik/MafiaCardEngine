export class BootstrapSessionUseCase {
    constructor(metadataRegistry, metadataGateway, storage) {
        this.metadataRegistry = metadataRegistry;
        this.metadataGateway = metadataGateway;
        this.storage = storage;
    }
    async execute() {
        await this.metadataRegistry.hydrate(this.metadataGateway);
        return { authenticated: Boolean(this.storage.accessToken), roles: this.metadataRegistry.roles() };
    }
}