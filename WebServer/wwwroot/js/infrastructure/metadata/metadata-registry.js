import { MetadataReady } from '../../metadata.js';

export class MetadataRegistry {
    #roles = new Map();
    #roleMetadata = new Map();
    #enums = null;

    async hydrate(metadataApi) {
        this.#enums = await MetadataReady;
        const roles = await metadataApi.roles();
        this.#roles = new Map((roles || []).map(role => [Number(role.signature), role]));
        const roleMetadata = await Promise.all(roles.map(async role => [Number(role.signature), await metadataApi.role(Number(role.signature))]));
        this.#roleMetadata = new Map(roleMetadata);
        return this;
    }

    enumName(type, numericValue) {
        return this.#enums?.[`${type}Names`]?.[Number(numericValue)] ?? null;
    }

    enumValue(type, enumName) {
        const value = this.#enums?.[type]?.[enumName];
        return value === undefined ? null : Number(value);
    }

    role(signature) {
        return this.#roles.get(Number(signature)) ?? null;
    }

    roleMetadata(signature) {
        return this.#roleMetadata.get(Number(signature)) ?? null;
    }

    roles() {
        return [...this.#roles.values()];
    }

    hasRole(signature) {
        return this.#roles.has(Number(signature));
    }
}