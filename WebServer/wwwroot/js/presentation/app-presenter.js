import { authView } from './views/auth.view.js';
import { hallView } from './views/hall.view.js';
import { lobbyView } from './views/lobby.view.js';
import { gameView } from './views/game.view.js';
import { renderContractCard } from './components/contract-card.component.js';
import { renderRoleDossier } from './components/role-dossier.component.js';
import { renderRoleDictionary } from './components/role-dictionary.component.js';
import { renderChatTerminal } from './components/chat-terminal.component.js';
import { renderGamePlayerCard } from './components/game-player-card.component.js';
import { renderGameHistory, renderMemoCards } from './components/game-history.component.js';

export class AppPresenter {
    constructor({ root, templates, locale, client }) {
        Object.assign(this, { root, templates, locale, client });
        this.viewRoot = null;
        this.unsubscribe = null;
        this.roleFilter = 'session';
        this.hallFilters = { fullness: 'all', title: '', host: '' };
        this.lastGameStageKey = null;
    }

    start() {
        this.unsubscribe = this.client.subscribe(state => this.render(state));
        this.render(this.client.state);
    }

    stop() { this.unsubscribe?.(); }

    render(state) {
        if (state.view !== 'game') this.lastGameStageKey = null;
        const factory = { auth: authView, hall: hallView, lobby: lobbyView, game: gameView }[state.view];
        if (!factory) return;
        const fragment = factory(this.templates);
        this.viewRoot = fragment.firstElementChild;
        this.locale.apply(this.viewRoot);
        this.#bindLanguage();
        const renderer = { auth: () => this.#auth(), hall: () => this.#hall(state.viewState || {}), lobby: () => this.#lobby(state.viewState || {}), game: () => this.#game(state.viewState || {}) }[state.view];
        renderer();
        this.root.replaceChildren(fragment);
        this.locale.apply(this.root);
    }

    #bindLanguage() {
        const select = this.viewRoot.querySelector('[data-action="language"]');
        if (!select) return;
        select.value = window.Locales.culture;
        document.documentElement.lang = window.Locales.culture;
        select.addEventListener('change', () => {
            window.Locales.setLanguage(select.value);
            document.documentElement.lang = window.Locales.culture;
            this.render(this.client.state);
        });
    }

    #auth() {
        const form = this.#bind('auth-form');
        let mode = 'login';
        const toggle = () => {
            const register = mode === 'register';
            const guest = mode === 'guest';
            this.#bind('password-label').classList.toggle('hidden', guest);
            form.elements.password.classList.toggle('hidden', guest);
            form.elements.password.required = !guest;
            ['confirm', 'inviteCode', 'nickname'].forEach((name, index) => {
                form.elements[name].classList.toggle('hidden', !register);
                form.elements[name].required = register && name !== 'nickname';
                this.#bind(['confirm-label', 'invite-label', 'nickname-label'][index]).classList.toggle('hidden', !register);
            });
            this.#bind('auth-submit').textContent = this.locale.t(register ? 'signUp' : guest ? 'enterAsGuest' : 'signIn');
        };
        this.viewRoot.querySelectorAll('[data-action="auth-tab"]').forEach(button => button.addEventListener('click', () => {
            mode = button.dataset.tab;
            this.viewRoot.querySelectorAll('[data-action="auth-tab"]').forEach(tab => tab.classList.toggle('active', tab === button));
            toggle();
        }));
        toggle();
        form.addEventListener('submit', event => {
            event.preventDefault();
            const data = new FormData(form);
            this.#run(async () => {
                if (mode === 'guest') return this.client.guest(data.get('username'));
                if (mode === 'register') {
                    if (data.get('password') !== data.get('confirm')) throw new Error('passwordMismatch');
                    return this.client.register(data.get('username'), data.get('password'), data.get('inviteCode'), data.get('nickname'));
                }
                return this.client.login(data.get('username'), data.get('password'));
            });
        });
    }

    #hall(view) {
        const notice = this.#bind('notice');
        notice.textContent = view.notice ? this.locale.t(view.notice) : '';
        notice.classList.toggle('hidden', !view.notice);
        const profile = view.profile;
        const avatar = this.#bind('profile-avatar');
        this.#bind('profile-name').textContent = profile?.nickname || profile?.username || '';
        avatar.src = window.RolePortraits.url('GENERAL_DIRECTOR');
        if (profile?.id != null) avatar.src = profile.avatarUrl || window.RolePortraits.url('GENERAL_DIRECTOR');
        avatar.addEventListener('error', () => { avatar.src = window.RolePortraits.url('GENERAL_DIRECTOR'); }, { once: true });
        this.viewRoot.querySelector('[data-action="sign-out"]').addEventListener('click', () => this.#run(() => this.client.logout()));
        this.viewRoot.querySelector('[data-action="refresh"]').addEventListener('click', () => this.#run(() => this.client.refreshHall()));
        this.viewRoot.querySelector('[data-action="upload-avatar"]').addEventListener('change', event => {
            const file = event.target.files?.[0];
            if (file) this.#run(() => this.client.uploadAvatar(file));
        });
        const page = Number(view.page || 0);
        this.#set(this.viewRoot, 'page', String(page + 1));
        this.viewRoot.querySelector('[data-action="previous-page"]').disabled = page <= 0;
        this.viewRoot.querySelector('[data-action="previous-page"]').addEventListener('click', () => this.#run(() => this.client.refreshHall(page - 1)));
        this.viewRoot.querySelector('[data-action="next-page"]').addEventListener('click', () => this.#run(() => this.client.refreshHall(page + 1)));
        this.viewRoot.querySelector('[data-action="filter-fullness"]').value = this.hallFilters.fullness;
        this.viewRoot.querySelector('[data-action="filter-title"]').value = this.hallFilters.title;
        this.viewRoot.querySelector('[data-action="filter-host"]').value = this.hallFilters.host;
        const applyFilters = () => {
            this.hallFilters.fullness = this.viewRoot.querySelector('[data-action="filter-fullness"]').value;
            this.hallFilters.title = this.viewRoot.querySelector('[data-action="filter-title"]').value.trim().toLocaleLowerCase();
            this.hallFilters.host = this.viewRoot.querySelector('[data-action="filter-host"]').value.trim().toLocaleLowerCase();
            this.#applyRoomFilters();
        };
        this.viewRoot.querySelector('[data-action="filter-fullness"]').addEventListener('change', applyFilters);
        this.viewRoot.querySelector('[data-action="filter-title"]').addEventListener('input', applyFilters);
        this.viewRoot.querySelector('[data-action="filter-host"]').addEventListener('input', applyFilters);
        this.viewRoot.querySelector('[data-action="create-room-modal"]').addEventListener('click', () => this.#createRoomModal());
        for (const room of view.rooms || []) {
            const row = this.templates.node('tpl-room-row');
            this.#set(row, 'title', room.title);
            this.#set(row, 'description', room.description || this.locale.t('defaultRoomDesc'));
            this.#set(row, 'seats', `${room.fullness}/${room.maxSeats}`);
            this.#set(row, 'host', room.hostNickname);
            this.#set(row, 'room-status', this.locale.t(!room.allowJoin ? 'roomUnavailable' : room.isFull ? 'roomFull' : 'roomOpen'));
            row.classList.toggle('is-unjoinable', !room.allowJoin);
            row.dataset.full = String(room.isFull);
            row.dataset.allowJoin = String(room.allowJoin);
            row.dataset.title = room.title.toLocaleLowerCase();
            row.dataset.host = room.hostNickname.toLocaleLowerCase();
            const joinButton = row.querySelector('[data-action="join"]');
            joinButton.disabled = !room.allowJoin;
            joinButton.addEventListener('click', () => {
                if (room.allowJoin) this.#run(() => this.client.joinRoom(room.id));
            });
            this.#bind('rooms').append(row);
        }
        this.#applyRoomFilters();
        this.#bind('rooms-empty').classList.toggle('hidden', this.#bind('rooms').children.length > 0);
    }

    #applyRoomFilters() {
        for (const row of this.#bind('rooms').children) {
            const matchesFullness = this.hallFilters.fullness === 'all' || (this.hallFilters.fullness === 'full' ? row.dataset.full === 'true' : row.dataset.full === 'false');
            const matchesTitle = row.dataset.title.includes(this.hallFilters.title);
            const matchesHost = row.dataset.host.includes(this.hallFilters.host);
            row.classList.toggle('hidden', !(matchesFullness && matchesTitle && matchesHost));
        }
        this.#bind('rooms-empty').classList.toggle('hidden', this.#bind('rooms').querySelectorAll('.room-row:not(.hidden)').length > 0);
    }

    #createRoomModal() {
        const fragment = this.templates.clone('tpl-create-room-modal');
        const modal = fragment.firstElementChild;
        this.locale.apply(modal);
        const form = modal.querySelector('[data-bind="create-room"]');
        const seats = modal.querySelector('[data-bind="seats"]');
        const clampSeats = value => Math.max(5, Math.min(50, Math.trunc(Number(value) || 5)));
        modal.querySelector('[data-action="seats-down"]').addEventListener('click', () => { seats.value = clampSeats(seats.value - 1); });
        modal.querySelector('[data-action="seats-up"]').addEventListener('click', () => { seats.value = clampSeats(Number(seats.value) + 1); });
        modal.querySelector('[data-action="close-create-room"]').addEventListener('click', () => modal.remove());
        form.addEventListener('submit', event => {
            event.preventDefault();
            const data = new FormData(form);
            this.#run(() => this.client.createRoom({ title: data.get('title'), description: data.get('description'), maxSeats: clampSeats(data.get('seats')) }));
        });
        this.viewRoot.querySelector('[data-slot="room-modal"]').replaceChildren(modal);
    }

    #lobby(view) {
        this.#set(this.viewRoot, 'room-title', view.room?.title || '');
        this.#set(this.viewRoot, 'lobby-status', this.locale.t('lobbyStatus'));
        for (const [index, player] of (view.participants || []).entries()) {
            const card = renderContractCard(this.templates, { ...player, canKick: view.isHost && Number(player.id) !== Number(view.currentUserId) }, index, { generalDirectorId: null }, {
                kick: id => this.#run(() => this.client.kickPlayer(id))
            });
            this.#bind('contracts').append(card);
        }
        for (const sectionData of view.roleSections || []) {
            const section = this.templates.node('tpl-team-role-section');
            this.#set(section, 'team', this.locale.t(`team_${sectionData.team}`));
            this.#bind('role-sections').append(section);
            for (const role of sectionData.roles) {
                const card = this.templates.node('tpl-role-setting-card');
                const generalDirector = Number(role.signature) === this.client.enumValue('RoleSignature', 'GENERAL_DIRECTOR');
                const count = generalDirector ? 1 : Number(view.settings?.rolePool?.[role.signature] || 0);
                this.#set(card, 'role-name', role.name);
                card.querySelector('[data-bind="unique"]').classList.toggle('hidden', !role.isUnique);
                this.#set(card, 'readonly-count', String(count));
                const counter = card.querySelector('[data-action="role-count"]');
                counter.value = String(count);
                counter.max = role.isUnique ? '1' : '';
                counter.classList.toggle('hidden', !view.isHost || generalDirector);
                card.querySelector('[data-bind="readonly-count"]').classList.toggle('hidden', view.isHost && !generalDirector);
                counter.addEventListener('change', () => {
                    const entered = Math.max(0, Math.trunc(Number(counter.value) || 0));
                    const next = role.isUnique ? Math.min(1, entered) : entered;
                    counter.value = String(next);
                    this.#run(() => this.client.updateRole(role.signature, next));
                });
                section.querySelector('[data-bind="roles"]').append(card);
            }
        }
        this.viewRoot.querySelector('[data-action="reset-roles"]').classList.toggle('hidden', !view.isHost);
        this.viewRoot.querySelector('[data-action="reset-roles"]').addEventListener('click', () => this.#run(() => this.client.resetRoles()));
        this.viewRoot.querySelector('[data-action="ready"]').addEventListener('click', () => this.#run(() => this.client.toggleReady()));
        const start = this.viewRoot.querySelector('[data-action="start"]');
        start.classList.toggle('hidden', !view.isHost);
        start.addEventListener('click', () => this.#run(() => this.client.startGame()));
        this.viewRoot.querySelector('[data-action="leave"]').addEventListener('click', () => this.#run(() => this.client.exitToHall()));
        const closeRoom = this.viewRoot.querySelector('[data-action="close-room"]');
        closeRoom.classList.toggle('hidden', !view.isHost);
        closeRoom.addEventListener('click', () => {
            if (window.confirm(`${this.locale.t('confirmCloseRoomTitle')}\n\n${this.locale.t('confirmCloseRoomPrompt')}`)) {
                this.#run(() => this.client.closeRoom());
            }
        });
        this.viewRoot.querySelector('[data-action="dictionary"]').addEventListener('click', () => this.#dictionary('session'));
    }

    #game(view) {
        const { game, participants = [], stageNames = {} } = view;
        if (!game) return;
        this.#set(this.viewRoot, 'stage', this.locale.t(view.stageLabelKey));
        this.#set(this.viewRoot, 'timer', `${this.locale.t('round')} ${game.fiscalDay}`);
        const aliveCount = participants.filter(player => !player.isFired).length;
        this.#set(this.viewRoot, 'active-count', this.locale.t('activeCount').replace('{n}', String(aliveCount)));
        const readiness = view.readiness;
        this.#set(this.viewRoot, 'readiness', readiness ? this.locale.t('readinessCount').replace('{ready}', String(readiness.playersReady)).replace('{total}', String(readiness.totalPlayers)) : '');
        const stage = Number(game.stage);
        const stageKey = `${stage}:${game.fiscalDay}`;
        const stageChanged = this.lastGameStageKey !== null && this.lastGameStageKey !== stageKey;
        this.lastGameStageKey = stageKey;
        const terminal = this.templates.node('tpl-game-terminal-stage');
        terminal.classList.toggle('stage-transition', stageChanged);
        this.#set(terminal, 'stage-kicker', this.locale.t('terminalKicker'));
        this.#set(terminal, 'stage-title', this.locale.t(view.stageLabelKey));
        this.#set(terminal, 'round', `${this.locale.t('round')} ${game.fiscalDay}`);
        const roleCardSlot = terminal.querySelector('[data-slot="role-card"]');
        const contentSlot = terminal.querySelector('[data-slot="stage-content"]');
        const cycleActions = terminal.querySelector('[data-bind="cycle-actions"]');
        const submitted = new Set(view.submittedActions || []);
        const actionButton = (key, action, disabled = false, style = '') => {
            const button = this.templates.node('tpl-cycle-action');
            button.type = 'button';
            button.textContent = this.locale.t(key);
            if (style) button.classList.add(style);
            button.disabled = Boolean(disabled);
            button.addEventListener('click', () => this.#run(action));
            cycleActions.append(button);
            return button;
        };
        const closeRoomAction = async () => {
            if (window.confirm(`${this.locale.t('confirmCloseRoomTitle')}\n\n${this.locale.t('confirmCloseRoomPrompt')}`)) {
                await this.client.closeRoom();
            }
        };
        const appendRoleCard = () => {
            if (!view.selfRole) return;
            roleCardSlot.append(renderRoleDossier(this.templates, view.selfRole, this.client.enumName('RoleSignature', view.selfRole.signature)));
        };

        participants.forEach((player, index) => {
            const signature = player.disclosedRole;
            const knownRole = signature == null ? null : this.client.role(signature);
            const card = renderGamePlayerCard(this.templates, {
                ...player,
                tokens: player.isSelf ? view.self?.tokens : null,
                roleLabel: knownRole?.name || ''
            }, {
                target: (id, checked) => this.client.selectTarget(id, checked)
            });
            const showOvertimeTarget = stage === stageNames.overtime && (player.canTarget || player.selected);
            card.querySelector('[data-bind="target-control"]').classList.toggle('hidden', !showOvertimeTarget);
            card.querySelector('[data-action="target"]').disabled = !player.canTarget;
            this.#bind('contracts').append(card);
        });

        if (stage === stageNames.introductory) {
            appendRoleCard();
            const content = this.templates.node('tpl-intro-stage-content');
            this.locale.apply(content);
            contentSlot.append(content);
            const ready = submitted.has('INTRO_READY');
            actionButton(ready ? 'youAreReady' : 'confirmAttendance', () => this.client.directorAction('INTRO_READY'), ready, 'primary');
        } else if (stage === stageNames.overtime) {
            appendRoleCard();
            const content = this.templates.node('tpl-overtime-stage-content');
            const executor = view.roleMetadata ? this.client.enumName('ExecutorType', view.roleMetadata.executorType) : 'NONE';
            const targetCount = ({ TARGET: 1, TARGET_TARGET: 2, TARGET_ANYTARGET: 2 })[executor] || 0;
            const helpKey = executor === 'TARGET' ? 'overtimeTargetHelpOne' : executor === 'TARGET_TARGET' ? 'overtimeTargetHelpTwo' : 'overtimeTargetHelpAny';
            this.#set(content, 'target-help', targetCount ? this.locale.t(helpKey) : '');
            const noAction = content.querySelector('[data-bind="no-action"]');
            noAction.textContent = executor === 'NONE' ? this.locale.t('overtimeNoActionText').replace('{role}', view.selfRole?.name || '') : '';
            const firedMessage = content.querySelector('[data-bind="fired-message"]');
            firedMessage.classList.toggle('hidden', !view.self?.isFired);
            noAction.classList.toggle('hidden', executor !== 'NONE' || view.self?.isFired);
            content.querySelector('[data-bind="target-help"]').classList.toggle('hidden', !targetCount || view.self?.isFired);
            const roleKey = this.client.enumName('RoleSignature', view.self?.role) || '';
            const isPingRole = /CLERK|ALUMNI|PING/i.test(roleKey) || /ping/i.test(view.selfRole?.ability || '');
            const pingPicker = content.querySelector('[data-bind="ping-picker"]');
            pingPicker.classList.toggle('hidden', !isPingRole || !targetCount || view.self?.isFired);
            const pingType = content.querySelector('[data-action="ping-type"]');
            pingType.value = String(view.selectedAbility ?? 0);
            pingType.addEventListener('change', () => this.client.selectAbility(pingType.value));
            const actionLocked = submitted.has('OVERTIME_ACTION') || submitted.has('OVERTIME_PARAMETERIZED_ACTION') || submitted.has('OVERTIME_SKIP');
            const skip = content.querySelector('[data-action="skip-night"]');
            skip.classList.toggle('hidden', Boolean(view.self?.isFired) || (executor === 'NONE' && view.isDirector));
            skip.disabled = actionLocked;
            skip.addEventListener('click', () => this.#run(() => this.client.skipOvertime()));
            const confirm = content.querySelector('[data-action="confirm-overtime"]');
            confirm.classList.toggle('hidden', !targetCount || Boolean(view.self?.isFired));
            confirm.disabled = actionLocked || (view.selectedTargets || []).length !== targetCount;
            confirm.addEventListener('click', () => {
                const ability = isPingRole ? Number(view.selectedAbility ?? 0) : null;
                this.#run(() => this.client.submitOvertime(ability));
            });
            contentSlot.append(content);
            this.locale.apply(content);
        } else if (stage === stageNames.morning) {
            const content = this.templates.node('tpl-morning-stage-content');
            content.querySelector('[data-bind="public-memos"]').append(renderMemoCards(this.templates, view.logs || [], false));
            content.querySelector('[data-bind="private-memos"]').append(renderMemoCards(this.templates, view.logs || [], true));
            contentSlot.append(content);
            this.locale.apply(content);
            if (view.isDirector) actionButton(submitted.has('DIRECTOR_START_BOARD') ? 'waitingColleagues' : 'conveneBoardButton', () => this.client.directorAction('DIRECTOR_START_BOARD'), submitted.has('DIRECTOR_START_BOARD'), 'primary');
            else this.#set(terminal, 'stage-kicker', this.locale.t('awaitingDirectorMeeting'));
        } else if (stage === stageNames.board) {
            const board = view.board || { candidates: [], vetoLeft: 0, canSkip: false };
            const content = this.templates.node('tpl-director-board-stage-content');
            this.#set(content, 'veto-left', `${this.locale.t('remainingVetoes')}: ${Number(board.vetoLeft || 0)}`);
            this.#set(content, 'board-notice', (board.candidates || []).length ? '' : this.locale.t('noCandidatesText'));
            const boardCandidates = content.querySelector('[data-bind="board-candidates"]');
            const nominatedIds = new Set((board.candidates || []).map(Number));
            const boardIds = board.canSkip ? participants.filter(player => !player.isFired && !player.isDirector).map(player => Number(player.id)) : [...nominatedIds];
            boardIds.forEach(id => {
                const player = participants.find(item => Number(item.id) === id);
                if (!player) return;
                const item = this.templates.node(view.isDirector ? 'tpl-board-candidate-card' : 'tpl-board-candidate-display');
                item.querySelector('[data-bind="name"]').textContent = player.nickname || player.name || '';
                item.querySelector('[data-bind="avatar"]').src = player.avatarUrl || window.RolePortraits.url('GENERAL_DIRECTOR');
                item.classList.toggle('selected', Number(view.selectedCandidate) === id);
                item.classList.toggle('is-nominated', nominatedIds.has(id));
                item.querySelector('[data-bind="nomination-marker"]').classList.toggle('hidden', !nominatedIds.has(id));
                if (view.isDirector) {
                    item.disabled = Boolean(player.isFired);
                    item.addEventListener('click', () => this.#run(() => this.client.selectBoardCandidate(id)));
                }
                boardCandidates.append(item);
            });
            content.querySelector('.board-controls').classList.toggle('hidden', !view.isDirector);
            const veto = content.querySelector('[data-action="veto"]');
            veto.disabled = !view.isDirector || Number(board.vetoLeft) < 1 || Boolean(view.vetoActive);
            veto.addEventListener('click', () => this.#run(() => this.client.setVeto(true)));
            const fire = content.querySelector('[data-action="fire"]');
            fire.disabled = !view.isDirector || view.selectedCandidate == null;
            fire.addEventListener('click', () => this.#run(() => this.client.fireSelectedTarget()));
            const mercy = content.querySelector('[data-action="mercy"]');
            mercy.disabled = !view.isDirector || !board.canSkip;
            mercy.addEventListener('click', () => this.#run(() => this.client.directorAction('DIRECTOR_SKIP')));
            contentSlot.append(content);
            this.locale.apply(content);
        } else if (stage === stageNames.evening) {
            const content = this.templates.node('tpl-evening-stage-content');
            const elected = participants.find(player => Number(player.id) === Number(view.selectedCandidate));
            if (elected) content.querySelector('[data-slot="elected-player"]').append(renderGamePlayerCard(this.templates, elected));
            contentSlot.append(content);
            this.locale.apply(content);
            if (view.isDirector) actionButton(submitted.has('EVENING_FINISH') ? 'waitingColleagues' : 'finalizeDismissal', () => this.client.directorAction('EVENING_FINISH'), submitted.has('EVENING_FINISH'), 'primary');
            else this.#set(terminal, 'stage-kicker', this.locale.t('eveningWaiting'));
        } else if (stage === stageNames.endgame) {
            const content = renderGameHistory(this.templates, view.endGameHistory, participants, this.client);
            contentSlot.append(content);
            this.locale.apply(content);
            actionButton(view.isHost ? 'closeRoom' : 'playAgain', view.isHost ? closeRoomAction : () => this.client.exitToHall(), false, view.isHost ? 'danger' : 'primary');
        }

        this.viewRoot.querySelector('[data-slot="terminal"]').append(terminal);
        if (view.channels?.length) {
            this.viewRoot.querySelector('[data-slot="chat"]').append(renderChatTerminal(this.templates, view.channels, view.messages || [], view.activeScope, {
                select: scope => this.client.selectChatScope(scope),
                send: message => this.#run(() => this.client.sendChat(message))
            }));
        }
        this.viewRoot.querySelector('[data-action="leave"]').addEventListener('click', () => this.#run(() => this.client.exitToHall()));
        const closeRoom = this.viewRoot.querySelector('[data-action="close-room"]');
        closeRoom.classList.toggle('hidden', !view.isHost || stage === stageNames.endgame);
        closeRoom.addEventListener('click', () => this.#run(closeRoomAction));
        this.viewRoot.querySelector('[data-action="dictionary"]').addEventListener('click', () => this.#dictionary('session'));
    }

    #dictionary(filter) {
        const roles = this.client.roleDictionary(filter);
        const modal = renderRoleDictionary(this.templates, roles, () => this.viewRoot.querySelector('[data-slot="dictionary"]')?.replaceChildren(), selected => this.#dictionary(selected), signature => this.client.enumName('RoleSignature', signature));
        this.locale.apply(modal);
        const slot = this.viewRoot.querySelector('[data-slot="dictionary"]');
        if (slot) slot.replaceChildren(modal);
        else this.viewRoot.append(modal);
    }

    #run(action) {
        Promise.resolve().then(action).catch(error => {
            const target = this.viewRoot?.querySelector('[data-bind="error"]');
            if (target) target.textContent = this.locale.t(error?.message || 'requestFailed');
        });
    }

    #bind(name) { return this.viewRoot.querySelector(`[data-bind="${name}"]`); }
    #set(root, name, value) { const element = root.querySelector(`[data-bind="${name}"]`); if (element) element.textContent = value ?? ''; }
}
