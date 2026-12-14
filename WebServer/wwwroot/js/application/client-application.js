import { projectLobbyState } from '../domain/models/lobby-state.js';
import { projectGameState } from '../domain/models/game-state.js';
import { projectPlayerSelfState } from '../domain/models/player-self-state.js';
import { projectHallRoom } from '../domain/models/hall-room.js';
import { AuthSession } from '../domain/models/auth-session.js';
import { AuthUseCase } from './use-cases/auth.use-case.js';
import { BootstrapSessionUseCase } from './use-cases/bootstrap-session.use-case.js';
import { HallUseCase } from './use-cases/hall.use-case.js';
import { ProfileUseCase } from './use-cases/profile.use-case.js';
import { LobbyUseCase } from './use-cases/lobby.use-case.js';
import { GameplayCycleUseCase } from './use-cases/gameplay-cycle.use-case.js';
import { RoleDictionaryUseCase } from './use-cases/role-dictionary.use-case.js';

const valueOf = result => result?.value ?? result;

export class ClientApplication {
    #store;
    #auth;
    #hall;
    #profile;
    #lobby;
    #gameplay;
    #metadata;
    #identity;
    #paranoiaGateway;
    #roomHubFactory;
    #paranoiaHubFactory;
    #storage;
    #roomHub = null;
    #paranoiaHub = null;
    #closingRoom = false;
    #room = null;
    #users = [];
    #avatarCache = new Map();
    #avatarRequests = new Map();
    #hallPage = 0;
    #settings = null;
    #game = null;
    #self = null;
    #roleMetadata = null;
    #board = null;
    #messages = [];
    #logs = [];
    #selectedTargets = new Set();
    #activeScope = null;
    #vetoActive = false;
    #readiness = null;
    #endGameHistory = null;
    #selectedCandidate = null;
    #hostId = null;
    #cycleKey = null;
    #submittedActions = new Set();
    #selectedAbility = 0;

    constructor({ store, authGateway, hallGateway, profileGateway, paranoiaGateway, metadataRegistry, roomHubFactory, paranoiaHubFactory, storage }) {
        this.#store = store;
        this.#auth = new AuthUseCase(authGateway);
        this.#hall = new HallUseCase(hallGateway);
        this.#profile = new ProfileUseCase(profileGateway);
        this.#lobby = new LobbyUseCase(paranoiaGateway);
        this.#gameplay = new GameplayCycleUseCase(paranoiaGateway);
        this.#metadata = metadataRegistry;
        this.#identity = () => authGateway.currentUser;
        this.#paranoiaGateway = paranoiaGateway;
        this.#roomHubFactory = roomHubFactory;
        this.#paranoiaHubFactory = paranoiaHubFactory;
        this.#storage = storage;
        this.roleDictionaryUseCase = new RoleDictionaryUseCase(metadataRegistry);
    }

    get state() {
        return this.#store.state;
    }

    subscribe(listener) {
        return this.#store.subscribe(listener);
    }

    enumValue(type, name) {
        return this.#metadata.enumValue(type, name);
    }

    enumName(type, number) {
        return this.#metadata.enumName(type, number);
    }

    role(signature) {
        return this.#metadata.role(signature);
    }

    async bootstrap(metadataGateway) {
        const bootstrap = new BootstrapSessionUseCase(this.#metadata, metadataGateway, this.#storage);
        const bootstrapped = await bootstrap.execute();
        const session = new AuthSession({
            accessToken: this.#storage.accessToken
        });
        if (bootstrapped.authenticated && session.authenticated) {
            try {
                const activeRoomId = this.#storage.activeRoomId;
                if (activeRoomId) {
                    try {
                        await this.joinRoom(Number(activeRoomId));
                        return;
                    } catch {
                        this.#storage.activeRoomId = null;
                    }
                }
                await this.#openHall();
            } catch (error) {
                if (!this.#storage.accessToken) {
                    this.#navigate('auth', {});
                    return;
                }
                throw error;
            }
        }
        else {
            this.#navigate('auth', {});
        }
    }

    async login(username, password) {
        await this.#auth.login(username, password);
        await this.#openHall();
    }

    async register(username, password, inviteCode, nickname) {
        await this.#auth.register(username, password, inviteCode, nickname);
        await this.#openHall();
    }

    async guest(username) {
        await this.#auth.guest(username);
        await this.#openHall();
    }

    async logout() {
        await this.#closeSession();
        await this.#auth.logout();
        this.#navigate('auth', {});
    }

    async sessionExpired() {
        await this.#closeSession();
        this.#navigate('auth', {});
    }

    async refreshHall(page = this.#hallPage, notice = null) {
        this.#hallPage = Math.max(0, Number(page) || 0);
        const [rooms, profileResult] = await Promise.all([this.#hall.discover(this.#hallPage), this.#profile.inspect().catch(() => null)]);
        const profileId = profileResult?.id ?? this.#identity()?.id;
        const avatarUrl = profileId == null ? null : await this.#loadAvatar(profileId);
        const profile = profileResult
            ? { ...profileResult, avatarUrl }
            : profileId == null ? null : { id: profileId, username: this.#identity()?.username ?? '', nickname: this.#identity()?.username ?? '', avatarUrl };
        const gameSignature = this.enumValue('GameSignature', 'PARANOIA_CORP');
        this.#navigate('hall', {
            rooms: (rooms || []).map(projectHallRoom).filter(room => room.game === gameSignature),
            profile,
            page: this.#hallPage,
            notice
        });
    }

    async createRoom(data) {
        const room = await this.#hall.create(data);
        await this.joinRoom(room.id);
    }

    async joinRoom(roomId) {
        const isResume = Number(this.#storage.activeRoomId) === Number(roomId);
        await this.#closeSession();
        const room = await this.#hall.room(roomId);
        if (!isResume && (room.allowJoin === false || room.AllowJoin === false)) throw new Error('roomJoinUnavailable');
        this.#room = room;
        this.#storage.activeRoomId = roomId;
        this.#hostId = Number(this.#room.host?.id);
        this.#roomHub = this.#roomHubFactory();
        const joined = await this.#roomHub.connect(roomId, this.#roomHandlers());
        this.#users = await Promise.all((joined.users || []).map(user => this.#withAvatar(user)));
        this.#settings = valueOf(await this.#lobby.settings(roomId));
        this.#paranoiaHub = this.#paranoiaHubFactory();
        await this.#connectParanoiaHub();
        if (!await this.#refreshGame()) this.#publishLobby();
    }

    async toggleReady() { await this.#lobby.ready(this.#roomHub, this.#room.id); }
    async startGame() {
        await this.#paranoiaGateway.start(this.#room.id);
        await this.#enterGame();
    }

    async uploadAvatar(file) {
        await this.#profile.upload(file);
        const profile = await this.#profile.inspect();
        this.#avatarCache.delete(Number(profile.id));
        const avatarUrl = await this.#loadAvatar(profile.id);
        this.#patch({ profile: { ...profile, avatarUrl } });
    }

    async #openHall(roomClosed = false) {
        await this.#closeSession();
        await this.refreshHall(this.#hallPage, roomClosed ? 'roomClosedByHost' : null);
    }

    #navigate(view, viewState) { this.#store.navigate(view, viewState); }
    #patch(patch) { this.#store.updateView(patch); }

    #roomHandlers() {
        return {
            playerConnected: user => this.#addUser(user),
            playerDisconnected: id => this.#setUserConnection(id, false),
            reconnected: joined => this.#restoreRoomConnection(joined),
            playerKicked: id => {
                if (Number(id) === Number(this.#identity()?.id)) this.#openHall();
                else { this.#users = this.#users.filter(user => Number(user.id) !== Number(id)); this.#publishLobby(); }
            },
            readyUpdated: (id, isReady) => { this.#users = this.#users.map(user => Number(user.id) === Number(id) ? { ...user, isReady } : user); this.#publishLobby(); },
            closed: () => { if (!this.#closingRoom) this.#openHall(true); }
        };
    }

    async #connectParanoiaHub() {
        await this.#paranoiaHub.connect({
            gameStarted: initial => {
                this.#hostId = Number(initial?.hostId ?? this.#room?.host?.id);
                this.#enterGame();
            },
            settingsChanged: settings => { this.#settings = valueOf(settings); this.#publishLobby(); },
            gameChanged: () => this.#refreshGame(),
            boardChanged: board => { this.#board = this.#projectBoard(valueOf(board)); this.#publishGame(); },
            readinessChanged: readiness => { this.#readiness = valueOf(readiness); this.#publishGame(); },
            candidateChanged: id => { this.#selectedCandidate = Number(id); this.#publishGame(); },
            candidateElected: id => { this.#selectedCandidate = Number(id); this.#refreshGame(); },
            vetoUsed: () => {
                if (this.#game && this.enumName('GameStage', this.#game.stage) === 'EVENING') {
                    this.#refreshGame();
                } else if (this.#board) {
                    this.#board = { ...this.#board, candidates: [], vetoLeft: Math.max(0, Number(this.#board.vetoLeft || 0) - 1), canSkip: true };
                    this.#vetoActive = true;
                    this.#selectedCandidate = null;
                }
                this.#publishGame();
            },
            publicNews: entries => {
                const items = Array.isArray(entries) ? entries : Array.isArray(entries?.$values) ? entries.$values : [entries];
                this.#logs.push(...items.map(entry => this.#projectMemo(entry, false)));
                this.#publishGame();
            },
            privateMemos: entries => {
                const items = Array.isArray(entries) ? entries : Array.isArray(entries?.$values) ? entries.$values : [entries];
                this.#logs.push(...items.map(entry => this.#projectMemo(entry, true)));
                this.#publishGame();
            },
            chatReceived: (senderName, scope, message) => {
                this.#messages.push({ senderName, scope: Number(scope), message, timestamp: new Date().toLocaleTimeString() });
                this.#publishGame();
            },
            gameEnded: history => {
                this.#endGameHistory = this.#projectEndGameHistory(valueOf(history));
                this.#refreshGame();
            },
            reconnected: () => this.#refreshGame()
        });
    }

    #projectMemo(entry, isPrivate) {
        const infoValue = Array.isArray(entry)
            ? entry[0]
            : entry?.info ?? entry?.Info ?? entry?.item1 ?? entry?.Item1 ?? (typeof entry === 'object' && entry !== null ? undefined : entry);
        const targetValue = Array.isArray(entry)
            ? entry[1]
            : entry?.target ?? entry?.Target ?? entry?.item2 ?? entry?.Item2 ?? null;
        const info = infoValue?.value ?? infoValue?.Value ?? infoValue;
        const target = targetValue?.value ?? targetValue?.Value ?? targetValue;
        const infoKey = info == null
            ? null
            : typeof info === 'string' && Number.isNaN(Number(info))
                ? info
                : this.enumName('InfoType', info);
        const roleSignature = typeof target === 'string' && Number.isNaN(Number(target))
            ? this.enumValue('RoleSignature', target)
            : target;
        const role = roleSignature == null ? null : this.#metadata.role(roleSignature);
        const targetPlayer = target == null ? null : this.#users.find(player => Number(player.id) === Number(target));
        let message = infoKey ? window.Locales.t(infoKey, window.Locales.t('memoUnavailable')) : window.Locales.t('memoUnavailable');
        if (role) message = message.replaceAll('{role}', role.name);
        const targetLabel = role?.name || targetPlayer?.nickname || targetPlayer?.name || (target == null ? '' : String(target));
        return { info: infoKey, target, targetLabel, private: isPrivate, message, timestamp: new Date().toLocaleTimeString() };
    }

    #projectEndGameHistory(history) {
        const read = (object, key) => object?.[key] ?? object?.[`${key[0].toUpperCase()}${key.slice(1)}`];
        const asArray = value => Array.isArray(value) ? value : Array.isArray(value?.$values) ? value.$values : [];
        const rounds = asArray(read(history, 'rounds') || history?.$values);
        return {
            winner: read(history, 'winner') ?? null,
            rounds: rounds.map(round => ({
                fiscalDay: read(round, 'fiscalDay'),
                firedPlayer: read(round, 'firedPlayer') ?? null,
                candidatesForFiring: asArray(read(round, 'candidatesForFiring')),
                overtimeActions: asArray(read(round, 'overtimeActions')).map(action => ({
                    executor: read(action, 'executor'),
                    executorRole: read(action, 'executorRole'),
                    targets: read(action, 'targets') || []
                }))
            }))
        };
    }

    #projectBoard(board = {}) {
        board ??= {};
        return {
            candidates: board.candidates ?? board.Candidates ?? [],
            vetoLeft: Number(board.vetoLeft ?? board.VetoLeft ?? 0),
            canSkip: Boolean(board.canSkip ?? board.CanSkip)
        };
    }

    async #enterGame() {
        if (!this.#room) return;
        if (!this.#paranoiaHub) this.#paranoiaHub = this.#paranoiaHubFactory();
        if (this.#paranoiaHub.connection?.state !== 'Connected') await this.#connectParanoiaHub();
        await this.#refreshGame();
    }

    async #refreshGame() {
        if (!this.#room) return false;
        try {
            const dto = valueOf(await this.#gameplay.state(this.#room.id));
            this.#game = projectGameState(dto);
            const cycleKey = `${this.#game.stage}:${this.#game.fiscalDay}`;
            if (cycleKey !== this.#cycleKey) {
                this.#cycleKey = cycleKey;
                this.#readiness = null;
                this.#submittedActions.clear();
                this.#selectedCandidate = null;
                this.#selectedTargets.clear();
                this.#selectedAbility = 0;
                if (Number(this.#game.stage) !== this.enumValue('GameStage', 'DIRECTOR_BOARD')) {
                    this.#board = null;
                    this.#vetoActive = false;
                }
                if (Number(this.#game.stage) === this.enumValue('GameStage', 'OVERTIME')) this.#logs = [];
            }
            const verification = await this.#gameplay.verify(this.#room.id);
            const selfDto = valueOf(verification.state);
            const nextSelf = projectPlayerSelfState(selfDto);
            if (!this.#roleMetadata || Number(this.#self?.role) !== Number(nextSelf.role)) this.#roleMetadata = this.#metadata.roleMetadata(nextSelf.role);
            this.#self = nextSelf;
            this.#publishGame();
            return true;
        } catch (error) {
            this.#patch({ error: error.message });
            return false;
        }
    }

    #publishLobby() {
        if (!this.#room) return;
        const lobby = projectLobbyState(this.#users, valueOf(this.#settings) || {}, this.#room.host?.id);
        lobby.settings.rolePool = this.#normalizeRolePool(lobby.settings.rolePool);
        this.#navigate('lobby', {
            room: this.#room,
            participants: lobby.participants,
            settings: lobby.settings,
            roleSections: this.#roleSections(),
            isHost: Number(this.#room.host?.id) === Number(this.#identity()?.id),
            currentUserId: Number(this.#identity()?.id)
        });
    }

    async updateRole(signature, count) {
        if (Number(signature) === this.enumValue('RoleSignature', 'GENERAL_DIRECTOR')) return;
        const role = this.#metadata.role(signature);
        const nextCount = Math.max(0, Math.trunc(Number(count) || 0));
        const boundedCount = role?.isUnique ? Math.min(1, nextCount) : nextCount;
        await this.#paranoiaHub.invoke('UpdateRole', this.#room.id, Number(signature), boundedCount);
        this.#settings = valueOf(await this.#lobby.settings(this.#room.id));
        this.#publishLobby();
    }

    async resetRoles() {
        await this.#paranoiaHub.invoke('ClearRoles', this.#room.id);
        this.#settings = valueOf(await this.#lobby.settings(this.#room.id));
        this.#publishLobby();
    }

    async kickPlayer(playerId) {
        await this.#roomHub.invoke('KickPlayer', this.#room.id, Number(playerId));
    }

    async closeRoom() {
        this.#closingRoom = true;
        try {
            await this.#roomHub.invoke('CloseRoom', this.#room.id);
        } finally {
            this.#closingRoom = false;
        }
        await this.#openHall(true);
    }

    #roleSections() {
        const teams = new Map();
        for (const role of this.#metadata.roles()) {
            const details = this.#metadata.roleMetadata(role.signature);
            const team = details ? this.enumName('Team', details.team) : null;
            if (!team) continue;
            if (!teams.has(team)) teams.set(team, []);
            teams.get(team).push({ ...role, team, roleKey: this.enumName('RoleSignature', role.signature) });
        }
        return [...teams].map(([team, roles]) => ({ team, roles }));
    }

    #normalizeRolePool(rolePool = {}) {
        return Object.fromEntries(Object.entries(rolePool).flatMap(([signature, count]) => {
            const numeric = Number(signature);
            const resolved = Number.isFinite(numeric) ? numeric : this.enumValue('RoleSignature', signature);
            return resolved == null ? [] : [[String(resolved), Number(count)]];
        }));
    }

    #publishGame() {
        if (!this.#game) return;
        const stage = Number(this.#game.stage);
        const stageName = this.enumName('GameStage', stage);
        const stageNames = {
            introductory: this.enumValue('GameStage', 'INTRODUCTORY'),
            overtime: this.enumValue('GameStage', 'OVERTIME'),
            morning: this.enumValue('GameStage', 'MORNING'),
            board: this.enumValue('GameStage', 'DIRECTOR_BOARD'),
            evening: this.enumValue('GameStage', 'EVENING'),
            endgame: this.enumValue('GameStage', 'ENDGAME')
        };
        const isDirector = Number(this.#identity()?.id) === Number(this.#game.generalDirectorId);
        const executorName = this.#roleMetadata ? this.enumName('ExecutorType', this.#roleMetadata.executorType) : null;
        const targetCount = ({ TARGET: 1, TARGET_TARGET: 2, TARGET_ANYTARGET: 2 })[executorName] || 0;
        const firedIds = new Set(this.#game.players.filter(player => player.isFired).map(player => Number(player.id)));
        const candidates = new Set((this.#board?.candidates || []).map(Number));
        const participants = this.#users.map((user, index) => {
            const isFired = firedIds.has(Number(user.id));
            const selectedCount = this.#selectedTargets.size;
            const isSelf = Number(user.id) === Number(this.#identity()?.id);
            const isGeneralDirector = Number(user.id) === Number(this.#game.generalDirectorId);
            const selfSelectedAsSecond = executorName === 'TARGET_ANYTARGET' && this.#selectedTargets.has(Number(this.#identity()?.id));
            const canTargetSelfSecond = executorName === 'TARGET_ANYTARGET' && (this.#selectedTargets.has(Number(user.id)) || selectedCount === 1);
            const canTargetOvertime = stage === stageNames.overtime && targetCount > 0 && !this.#self?.isFired && !isFired && !isGeneralDirector &&
                (isSelf ? canTargetSelfSecond : !selfSelectedAsSecond && (this.#selectedTargets.has(Number(user.id)) || selectedCount < targetCount));
            const canTargetBoard = stage === stageNames.board && isDirector && !isFired && Number(user.id) !== Number(this.#game.generalDirectorId) &&
                (Boolean(this.#board?.canSkip) || candidates.has(Number(user.id)));
            const disclosedRole = isSelf ? this.#self?.role : isGeneralDirector ? this.enumValue('RoleSignature', 'GENERAL_DIRECTOR') : null;
            return { ...user, isFired, isHost: Number(user.id) === Number(this.#hostId ?? this.#room.host?.id), contractNumber: index + 1, isDirector: isGeneralDirector, disclosedRole, canTarget: canTargetOvertime || canTargetBoard, selected: this.#selectedTargets.has(Number(user.id)), isSelf };
        });
        const stageLabelKey = ({ INTRODUCTORY: 'phase_Intro', OVERTIME: 'phase_Overtime', MORNING: 'phase_Morning', DIRECTOR_BOARD: 'phase_BoardMeeting', EVENING: 'phase_Evening', ENDGAME: 'phase_EndGame' })[stageName] || 'phase_Intro';
        const privateScopes = (this.#roleMetadata?.chatScopes || []).map(scope => ({ scope: Number(scope.chatScope), name: this.enumName('ChatScope', scope.chatScope), readOnly: Boolean(scope.isReadOnly), isPrivate: true }));
        const generalAlive = this.enumValue('ChatScope', 'GENERAL_ALIVE');
        const firedScope = this.enumValue('ChatScope', 'FIRED');
        const channelList = [
            { scope: generalAlive, name: 'GENERAL_ALIVE', readOnly: false, isPrivate: false },
            ...privateScopes.filter(item => item.name !== 'GENERAL_ALIVE' && item.name !== 'FIRED'),
            { scope: firedScope, name: 'FIRED', readOnly: false, isPrivate: false }
        ].filter(item => item.scope != null);
        const channels = this.#self?.isFired ? channelList.filter(item => item.name === 'FIRED') : channelList.filter(item => item.name !== 'FIRED');
        const channelAvailable = item => this.#self?.isFired ? item.name === 'FIRED' :
            item.name === 'GENERAL_ALIVE' ? stage !== stageNames.overtime :
                item.name === 'FIRED' ? false : item.isPrivate ? stage === stageNames.overtime : false;
        channels.forEach(item => { item.enabled = channelAvailable(item); });
        if (!channels.some(item => item.scope === Number(this.#activeScope) && item.enabled)) this.#activeScope = channels.find(item => item.enabled)?.scope ?? channels[0]?.scope ?? null;
        this.#navigate('game', {
            room: this.#room,
            game: this.#game,
            isHost: Number(this.#room.host?.id) === Number(this.#identity()?.id),
            stageName,
            stageLabelKey,
            stageNames,
            participants,
            self: this.#self,
            selfRole: this.#metadata.role(this.#self?.role),
            roleMetadata: this.#roleMetadata,
            isDirector,
            board: this.#board,
            selectedCandidate: this.#selectedCandidate,
            vetoActive: this.#vetoActive,
            readiness: this.#readiness,
            endGameHistory: this.#endGameHistory,
            submittedActions: [...this.#submittedActions],
            messages: this.#messages,
            logs: this.#logs,
            channels,
            activeScope: this.#activeScope,
            selectedTargets: [...this.#selectedTargets],
            selectedAbility: this.#selectedAbility
        });
    }

    async #addUser(user) {
        const participant = await this.#withAvatar(user);
        const index = this.#users.findIndex(item => Number(item.id) === Number(user.id));
        if (index >= 0) this.#users[index] = { ...this.#users[index], ...participant };
        else this.#users.push(participant);
        this.#publishCurrentView();
    }

    #setUserConnection(userId, isConnected) {
        this.#users = this.#users.map(user => Number(user.id) === Number(userId) ? { ...user, isConnected } : user);
        this.#publishCurrentView();
    }

    async #restoreRoomConnection(joined) {
        this.#users = await Promise.all((joined.users || []).map(user => this.#withAvatar(user)));
        this.#publishCurrentView();
    }

    #publishCurrentView() {
        if (this.#game) this.#publishGame();
        else this.#publishLobby();
    }

    async #withAvatar(user) {
        return {
            ...user,
            isConnected: Boolean(user.isConnected ?? user.IsConnected ?? true),
            avatarUrl: await this.#loadAvatar(user.id)
        };
    }

    async #loadAvatar(userId) {
        const id = Number(userId);
        if (this.#avatarCache.has(id)) return this.#avatarCache.get(id);
        if (this.#avatarRequests.has(id)) return this.#avatarRequests.get(id);
        const request = this.#profile.avatar(id).catch(() => null).then(url => {
            this.#avatarCache.set(id, url);
            this.#avatarRequests.delete(id);
            return url;
        });
        this.#avatarRequests.set(id, request);
        return request;
    }

    roleDictionary(filter = 'all') {
        const roles = filter === 'session'
            ? this.roleDictionaryUseCase.forSession(Object.keys(this.#normalizeRolePool(this.#settings?.rolePool || {})))
            : this.roleDictionaryUseCase.all();
        return roles.map(role => {
            const details = this.#metadata.roleMetadata(role.signature);
            return { ...role, team: details ? this.enumName('Team', details.team) : 'UNKNOWN' };
        });
    }

    selectTarget(playerId, selected) {
        const id = Number(playerId);
        const executor = this.#roleMetadata ? this.enumName('ExecutorType', this.#roleMetadata.executorType) : null;
        const max = this.#publishTargetCount();
        const player = this.#game?.players.find(item => Number(item.id) === id);
        if (selected) {
            const isAlive = player && !player.isFired;
            const isSelf = id === Number(this.#identity()?.id);
            const canSelfSecond = executor === 'TARGET_ANYTARGET' && this.#selectedTargets.size === 1 && !this.#selectedTargets.has(id);
            if (!isAlive || id === Number(this.#game?.generalDirectorId) || this.#self?.isFired || this.#selectedTargets.size >= max || (isSelf && !canSelfSecond)) return;
            this.#selectedTargets.add(id);
        } else {
            const selfId = Number(this.#identity()?.id);
            const selfSelectedAsSecond = executor === 'TARGET_ANYTARGET' && this.#selectedTargets.has(selfId);
            if (selfSelectedAsSecond && id !== selfId) return;
            this.#selectedTargets.delete(id);
        }
        this.#publishGame();
    }

    async submitOvertime(selectedAbility = null) {
        const targetIds = [...this.#selectedTargets];
        const expected = this.#publishTargetCount();
        if (targetIds.length !== expected) return;
        const executor = this.#roleMetadata ? this.enumName('ExecutorType', this.#roleMetadata.executorType) : null;
        if (executor === 'TARGET_ANYTARGET' && targetIds[0] === Number(this.#identity()?.id)) return;
        const parameter = selectedAbility == null ? null : Number(selectedAbility);
        const action = parameter == null ? 'OVERTIME_ACTION' : 'OVERTIME_PARAMETERIZED_ACTION';
        await this.#sendAction(action, { targetIds, ...(parameter == null ? {} : { selectedAbility: parameter }) });
    }

    selectAbility(value) {
        const ability = Number(value);
        if (Number.isInteger(ability) && ability >= 0 && ability <= 3) this.#selectedAbility = ability;
        this.#publishGame();
    }

    async skipOvertime() { await this.#sendAction('OVERTIME_SKIP'); }

    async #sendAction(actionName, data = {}) {
        const actionType = this.enumValue('SubmitPlayerAction', actionName);
        if (actionType == null) throw new Error('metadataUnavailable');
        await this.#gameplay.submit(this.#room.id, actionType, data);
        this.#submittedActions.add(actionName);
        this.#selectedTargets.clear();
        await this.#refreshGame();
    }

    #publishTargetCount() {
        const name = this.#roleMetadata ? this.enumName('ExecutorType', this.#roleMetadata.executorType) : null;
        return ({ TARGET: 1, TARGET_TARGET: 2, TARGET_ANYTARGET: 2 })[name] || 0;
    }

    async directorAction(actionName) { await this.#sendAction(actionName); }
    async fireSelectedTarget() {
        if (this.#selectedCandidate == null) return;
        await this.#sendAction('DIRECTOR_FIRE');
    }
    async setVeto(checked) {
        this.#vetoActive = Boolean(checked);
        if (checked) {
            try { await this.#sendAction('DIRECTOR_VETO'); }
            catch (error) { this.#vetoActive = false; throw error; }
        } else this.#publishGame();
    }
    async selectBoardCandidate(targetId) {
        await this.#sendAction('DIRECTOR_SELECT_CANDIDATE', { targetId: Number(targetId) });
        this.#selectedCandidate = Number(targetId);
        this.#publishGame();
    }
    async sendChat(message) {
        const active = this.#roleMetadata?.chatScopes?.find(item => Number(item.chatScope) === Number(this.#activeScope));
        if (message && this.#activeScope != null && (!active || !active.isReadOnly)) await this.#paranoiaHub.invoke('SendChat', this.#room.id, Number(this.#activeScope), String(message));
    }
    selectChatScope(scope) {
        const channel = this.state.viewState?.channels?.find(item => Number(item.scope) === Number(scope));
        if (channel?.enabled) this.#activeScope = Number(scope);
        this.#publishGame();
    }

    async returnToLobby() {
        if (this.#paranoiaHub) await this.#paranoiaHub.close();
        this.#game = this.#self = this.#roleMetadata = this.#board = null;
        this.#messages = []; this.#logs = []; this.#selectedTargets.clear(); this.#vetoActive = false;
        this.#paranoiaHub = this.#paranoiaHubFactory();
        await this.#connectParanoiaHub();
        this.#settings = valueOf(await this.#lobby.settings(this.#room.id));
        this.#publishLobby();
    }

    async exitToHall() {
        await this.#closeSession();
        await this.refreshHall();
    }

    async #closeSession() {
        if (this.#paranoiaHub) await this.#paranoiaHub.close();
        if (this.#roomHub) await this.#roomHub.close();
        this.#paranoiaHub = this.#roomHub = null;
        this.#room = this.#settings = this.#game = this.#self = this.#roleMetadata = this.#board = null;
        this.#hostId = null;
        this.#readiness = this.#endGameHistory = this.#selectedCandidate = this.#cycleKey = null;
        this.#submittedActions.clear();
        for (const url of this.#avatarCache.values()) if (url) URL.revokeObjectURL(url);
        this.#avatarCache.clear();
        this.#avatarRequests.clear();
        this.#users = [];
        this.#messages = [];
        this.#logs = [];
        this.#selectedTargets.clear();
        this.#activeScope = null;
        this.#vetoActive = false;
        this.#storage.activeRoomId = null;
    }
}