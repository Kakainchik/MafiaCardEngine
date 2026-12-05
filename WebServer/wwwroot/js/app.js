import { StateStore } from './application/state-store.js';
import { ClientApplication } from './application/client-application.js';
import { TemplateEngine } from './presentation/template-engine.js';
import { AppPresenter } from './presentation/app-presenter.js';
import { LocaleResolver } from './infrastructure/localization/locale-resolver.js';
import { BrowserStorageAdapter } from './infrastructure/storage/browser-storage.adapter.js';
import { MetadataRegistry } from './infrastructure/metadata/metadata-registry.js';
import { AuthApiAdapter } from './infrastructure/http/auth-api.adapter.js';
import { ProfileApiAdapter } from './infrastructure/http/profile-api.adapter.js';
import { MetadataApiAdapter } from './infrastructure/http/metadata-api.adapter.js';
import { HallApiAdapter } from './infrastructure/http/hall-api.adapter.js';
import { ParanoiaApiAdapter } from './infrastructure/http/paranoia-api.adapter.js';
import { RoomHubAdapter } from './infrastructure/hubs/room-hub.adapter.js';
import { ParanoiaHubAdapter } from './infrastructure/hubs/paranoia-hub.adapter.js';

const store = new StateStore();
const templates = new TemplateEngine();
const locale = new LocaleResolver();
const storage = new BrowserStorageAdapter();
const metadata = new MetadataRegistry();
const authGateway = new AuthApiAdapter();
const profileGateway = new ProfileApiAdapter();
const metadataGateway = new MetadataApiAdapter();
const hallGateway = new HallApiAdapter();
const paranoiaGateway = new ParanoiaApiAdapter();
const client = new ClientApplication({
    store,
    authGateway,
    hallGateway,
    profileGateway,
    paranoiaGateway,
    metadataRegistry: metadata,
    roomHubFactory: () => new RoomHubAdapter(storage.accessToken),
    paranoiaHubFactory: () => new ParanoiaHubAdapter(storage.accessToken),
    storage
});
const presenter = new AppPresenter({
    root: document.querySelector('#app'),
    templates,
    locale,
    client
});

async function compose() {
    await templates.load();
    presenter.start();
    await client.bootstrap(metadataGateway);
}

window.addEventListener('auth-expired', () => client.sessionExpired());
compose().catch(error => {
    if (client.state.view === 'auth') return;
    document.querySelector('#app').textContent = locale.t(error?.message || 'metadataUnavailable');
});