import { MetadataGatewayPort } from '../../domain/ports/metadata-gateway.port.js';

export class MetadataApiAdapter extends MetadataGatewayPort {
    constructor(api = window.API) { 
        super(); 
        this.api = api; 
    }

    roles() { 
        return this.api.getRoleDirectory(); 
    }

    role(signature) { 
        return this.api.getRoleMetadata(signature); 
    }

    enums() { 
        return window.MetadataReady; 
    }
}