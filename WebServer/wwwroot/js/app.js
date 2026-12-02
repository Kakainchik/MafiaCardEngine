// Paranoia Corp - Main Application Controller

// HTML-escape any user-controlled / server-provided text before it goes into innerHTML.
function esc(value) {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}


const App = {
    state: {
        currentScreen: 'auth', // 'auth' | 'hall' | 'room' | 'game'
        mobileTab: 'workspace', // 'workspace' | 'roster' | 'comms'
        roomId: null,
        roomData: null,
        gameState: null,
        activeChatScope: 'PUBLIC',
        chatMessages: {},
        roleDirectory: [],
        selectedOvertimeTargets: [],
        sel: [null, null],
        overtimeSkipped: false,
        directorSelectedCandidate: null,
        activeModal: null,
        inspectingRole: null
    },

    async init() {
        this.bindEvents();

        // Check language
        const currentLang = Locales.culture;
        document.documentElement.lang = currentLang;

        // Load roles catalogue
        try {
            this.state.roleDirectory = await API.getRoleDirectory();
        } catch (e) {
            console.warn('Could not prefetch role directory:', e);
        }

        if (API.isAuthenticated()) {
            this.showHall();
        } else {
            this.showAuth();
        }
    },

    bindEvents() {
        window.addEventListener('auth-expired', () => {
            this.showAuth();
            this.showToast(Locales.t('sessionExpired'), true);
        });

        window.addEventListener('paranoia-room-updated', async (e) => {
            if (this.state.currentScreen === 'room' && this.state.roomId === e.detail.roomId) {
                await this.refreshRoom();
            }
        });

        window.addEventListener('paranoia-room-closed', async (e) => {
            const inRoom = (this.state.currentScreen === 'room' || this.state.currentScreen === 'game')
                && this.state.roomId === e.detail.roomId;
            if (!inRoom) return;
            try { await API.leaveParanoiaRoom(e.detail.roomId); } catch (_) { /* room is already gone */ }
            this.state.activeModal = null;
            this.state.gameState = null;
            this.state.roomData = null;
            this.showToast(Locales.t('roomClosedByHost'));
            this.showHall();
        });

        window.addEventListener('paranoia-game-started', (e) => {
            if (this.state.roomId === e.detail.roomId) {
                this.showGame(e.detail.roomId);
            }
        });

        window.addEventListener('paranoia-state-changed', async (e) => {
            if (this.state.currentScreen === 'game' && this.state.roomId === e.detail.roomId) {
                await this.refreshGameState();
            }
        });

        window.addEventListener('paranoia-chat-updated', async (e) => {
            if (this.state.currentScreen === 'game' && this.state.roomId === e.detail.roomId) {
                await this.refreshChat(e.detail.scope);
            }
        });

        window.addEventListener('paranoia-morning-brief', async (e) => {
            if (this.state.currentScreen === 'game' && this.state.roomId === e.detail.roomId) {
                await this.refreshGameState();
            }
        });
    },

    async setLanguage(lang) {
        Locales.setLanguage(lang);
        document.documentElement.lang = lang;
        try {
            this.state.roleDirectory = await API.getRoleDirectory();
        } catch (_) { }
        if (this.state.currentScreen === 'game') {
            await this.refreshGameState();
        } else if (this.state.currentScreen === 'room') {
            await this.refreshRoom();
        } else {
            this.render();
        }
    },

    toggleLanguage() {
        const next = Locales.current.toLowerCase().startsWith('en') ? 'ru-RU' : 'en-US';
        this.setLanguage(next);
    },

    setMobileTab(tab) {
        this.state.mobileTab = tab;
        const grid = document.querySelector('.game-grid');
        if (grid) {
            grid.classList.remove('view-active-workspace', 'view-active-roster', 'view-active-comms');
            grid.classList.add(`view-active-${tab}`);
        }
        document.querySelectorAll('.mobile-tab-btn').forEach(btn => {
            btn.classList.toggle('active', btn.dataset.tab === tab);
        });
    },

    showToast(message, isError = false) {
        let toast = document.getElementById('toast');
        if (!toast) {
            toast = document.createElement('div');
            toast.id = 'toast';
            toast.setAttribute('role', 'status');
            document.body.appendChild(toast);
        }
        clearTimeout(this._toastTimer);
        toast.textContent = message;
        toast.classList.toggle('is-error', !!isError);
        toast.style.display = 'block';
        toast.style.opacity = '1';
        this._toastTimer = setTimeout(() => {
            toast.style.opacity = '0';
            setTimeout(() => { toast.style.display = 'none'; }, 200);
        }, 3200);
    },

    // Navigation Screen Methods
    showAuth() {
        API.stopPolling();
        this.state.currentScreen = 'auth';
        this.state.roomId = null;
        this.render();
    },

    async showHall() {
        API.stopPolling();
        this.state.currentScreen = 'hall';
        this.state.roomId = null;
        this.render();
        await this.refreshHallRooms();

        // Players wait in the hall until the host opens a room: refresh the list periodically.
        if (this.hallTimer) clearInterval(this.hallTimer);
        this.hallTimer = setInterval(() => {
            if (this.state.currentScreen === 'hall') {
                this.refreshHallRooms(true);
            } else {
                clearInterval(this.hallTimer);
                this.hallTimer = null;
            }
        }, 4000);
    },

    async showRoom(roomId) {
        this.state.currentScreen = 'room';
        this.state.roomId = roomId;
        this.render();
        await API.connectSignalR(roomId);
        await this.refreshRoom();
    },

    async showGame(roomId) {
        this.state.currentScreen = 'game';
        this.state.roomId = roomId;
        this.render();
        await API.connectSignalR(roomId);
        await this.refreshGameState();
    },

    // Data Fetching
    async refreshHallRooms(silent = false) {
        try {
            const rooms = await API.getRooms(1);
            this.state.hallRooms = rooms || [];
            this.renderHallList();
        } catch (e) {
            if (!silent) this.showToast(e.message, true);
        }
    },

    async refreshRoom() {
        try {
            const data = await API.getParanoiaRoom(this.state.roomId);
            this.state.roomData = data;
            if (data.isGameStarted) {
                this.showGame(this.state.roomId);
                return;
            }
            this.render();
        } catch (e) {
            this.showToast(e.message, true);
        }
    },

    async refreshGameState() {
        try {
            const state = await API.getGameState(this.state.roomId);
            if (this.state.gameState && this.state.gameState.phase !== state.phase) { this.state.sel = [null, null]; this.state.selectedOvertimeTargets = []; }
            this.state.gameState = state;

            // The director's selection lives on the server: never keep a stale id from a previous round / after a veto
            this.state.directorSelectedCandidate = (state.phase === 'BoardMeeting' && state.boardMeeting?.selectedCandidate != null)
                ? state.boardMeeting.selectedCandidate
                : null;

            // Ensure active chat scope is valid
            const scopes = state.availableChatScopes || [];
            if (!scopes.some(s => s.scope === this.state.activeChatScope)) {
                this.state.activeChatScope = scopes[0]?.scope || 'PUBLIC';
            }

            this.render();
            await this.refreshChat(this.state.activeChatScope);
        } catch (e) {
            console.error('Failed to refresh game state:', e);
        }
    },

    async refreshChat(scope) {
        try {
            const msgs = await API.getChat(this.state.roomId, scope);
            this.state.chatMessages[scope] = msgs || [];
            this.renderChatMessages();
        } catch (e) {
            console.warn('Failed to fetch chat for scope:', scope, e);
        }
    },

    // Main Render Switch
    render() {
        const appEl = document.getElementById('app');
        if (!appEl) return;

        let contentHtml = '';
        switch (this.state.currentScreen) {
            case 'auth':
                contentHtml = this.renderAuthView();
                break;
            case 'hall':
                contentHtml = this.renderHallView();
                break;
            case 'room':
                contentHtml = this.renderRoomView();
                break;
            case 'game':
                contentHtml = this.renderGameView();
                break;
        }

        const headerHtml = this.renderHeader();
        const modalHtml = this.renderModal();
        const mobileNavHtml = this.state.currentScreen === 'game' ? this.renderMobileNav() : '';

        // Keep what the player is typing in chat across re-renders
        const prevChat = document.getElementById('chat-input');
        const chatDraft = prevChat ? { value: prevChat.value, focus: document.activeElement === prevChat, pos: prevChat.selectionStart } : null;

        appEl.innerHTML = `
      ${headerHtml}
      <div class="main-content">
        ${contentHtml}
      </div>
      ${mobileNavHtml}
      ${modalHtml}
    `;

        // Attach listeners after DOM update
        this.attachDomEvents();

        if (chatDraft) {
            const el = document.getElementById('chat-input');
            if (el && !el.disabled) {
                el.value = chatDraft.value;
                if (chatDraft.focus) { el.focus(); try { el.setSelectionRange(chatDraft.pos, chatDraft.pos); } catch (_) { } }
            }
        }
        this.renderChatMessages();
    },

    // ───────── Small helpers ─────────
    T(key, vars) {
        let s = Locales.t(key);
        if (vars) s = s.replace(/\{(\w+)\}/g, (_, n) => (vars[n] ?? ''));
        return s;
    },

    avatar(name) {
        const ch = String(name || '?').trim().charAt(0).toUpperCase() || '?';
        return `<span class="avatar">${esc(ch)}</span>`;
    },

    loadingBlock(text) {
        return `<div class="loading"><div class="spinner"></div><span>${esc(text || Locales.t('loading'))}</span></div>`;
    },

    PHASE_ICONS: { Intro: '📋', Overtime: '🌙', Morning: '☀️', BoardMeeting: '🗳️', Evening: '🌆', EndGame: '🏁' },

    renderHeader() {
        const isEn = Locales.current === 'en';
        const gs = this.state.gameState;
        const isGame = this.state.currentScreen === 'game' && gs;

        let statusBar = '';
        if (isGame) {
            const phaseTitle = gs.phaseTitle || Locales.t('phase_' + gs.phase);
            statusBar = `
        <div class="portal-status-bar">
          <span class="pill pill-accent">${esc(phaseTitle)}</span>
          ${gs.phase !== 'EndGame' && gs.phase !== 'Intro' ? `<span class="pill">${Locales.t('round')} ${esc(gs.fiscalTurn)}</span>` : ''}
        </div>
      `;
        }

        const langBtn = `<button class="btn-utility" id="btn-toggle-lang" title="${esc(Locales.t('language'))}"><span class="btn-label">${isEn ? 'EN' : 'RU'}</span></button>`;
        const rolesBtn = `<button class="btn-utility" id="btn-browse-roles" title="${esc(Locales.t('browseRoles'))}"><span class="btn-label">${Locales.t('browseRoles')}</span></button>`;
        let userActions;
        if (API.isAuthenticated()) {
            userActions = `
        ${isGame && gs.isRoomHost && gs.phase !== 'EndGame' ? `<button class="btn-utility" id="btn-end-game-early" title="${esc(Locales.t('endGameEarly'))}"><span class="btn-label">${Locales.t('endGameEarly')}</span></button>` : ''}
        ${isGame ? `<button class="btn-utility" id="btn-toggle-dossier" title="${esc(Locales.t('myDossier'))}"><span class="btn-label">${Locales.t('myDossier')}</span></button>` : ''}
        ${rolesBtn}
        ${langBtn}
        <button class="user-chip" id="btn-profile" title="${esc(API.user.username)}">${this.avatarHtml(API.user.id, API.user.username, 'avatar-sm')}<span>${Locales.t('account')}</span></button>
        <button class="btn-utility" id="btn-sign-out" title="${esc(Locales.t('signOut'))}"><span class="btn-label">${Locales.t('signOut')}</span></button>
      `;
        } else {
            userActions = `${rolesBtn}${langBtn}`;
        }

        return `
      <header class="portal-header">
        <div class="portal-brand">
          <span class="portal-seal-icon">P</span>
          <span class="brand-text">${Locales.t('brand')}</span>
        </div>
        ${statusBar}
        <div class="header-actions">${userActions}</div>
      </header>
    `;
    },

    // 1. Auth
    renderAuthView() {
        return `
      <div class="workspace-column" style="justify-content:center;">
        <div class="page page-narrow">
          <div class="card">
            <div class="card-head">
              <div>
                <h1 class="card-title">${Locales.t('authHeader')}</h1>
                <p class="card-sub">${Locales.t('authSubhead')}</p>
              </div>
            </div>
            <div class="card-body">
              <div class="auth-tabs"><button type="button" class="auth-tab active" data-mode="in">${Locales.t('signIn')}</button><button type="button" class="auth-tab" data-mode="up">${Locales.t('signUp')}</button></div>
              <form id="form-auth" class="col mode-in">
                <div class="field only-up"><label for="auth-nick">${Locales.t('nicknameOptional')}</label>
                  <input class="form-input" id="auth-nick" maxlength="24" autocomplete="nickname" /></div>
                <div class="field">
                  <label for="auth-username">${Locales.t('login')}</label>
                  <input class="form-input" id="auth-username" required autocomplete="username" placeholder="${esc(Locales.t('usernamePlaceholder'))}" />
                </div>
                <div class="field">
                  <label for="auth-password">${Locales.t('password')}</label>
                  <input class="form-input" id="auth-password" type="password" required autocomplete="current-password" placeholder="••••••••" />
                </div>
                <div class="field only-up"><label for="auth-password2">${Locales.t('password')}(2)</label>
                  <input class="form-input" id="auth-password2" type="password" autocomplete="new-password" placeholder="••••••••" /></div>
                <div class="field only-up"><label for="auth-invite">${Locales.t('inviteCode')}</label>
                  <input class="form-input" id="auth-invite" inputmode="numeric" maxlength="5" pattern="[0-9]{5}" autocomplete="off" placeholder="${Locales.t('inviteCodePlaceholder')}" /></div>
                <button type="submit" class="btn-primary btn-lg btn-block only-in" id="btn-submit-signin">${Locales.t('signIn')}</button>
                <button type="button" class="btn-primary btn-lg btn-block only-up" id="btn-submit-signup">${Locales.t('signUp')}</button>
              </form>

              <div class="row muted small"><hr class="divider grow"><span>${Locales.t('or')}</span><hr class="divider grow"></div>

              <div class="col" style="gap:8px;">
                <button class="btn-secondary btn-lg btn-block" id="btn-guest-login">${Locales.t('enterAsGuest')}</button>
                <p class="muted small" style="text-align:center;">${Locales.t('guestHint')}</p>
              </div>

              <details>
                <summary class="muted small" style="cursor:pointer; text-align:center;">${Locales.t('adminSection')}</summary>
                <form id="form-admin" class="col" style="margin-top:12px; gap:10px;">
                  <input class="form-input" id="admin-login" required autocomplete="username" placeholder="${esc(Locales.t('adminLoginPlaceholder'))}" />
                  <input class="form-input" id="admin-password" type="password" required autocomplete="current-password" placeholder="••••••••" />
                  <button type="submit" class="btn-primary">${Locales.t('adminSignIn')}</button>
                </form>
              </details>
            </div>
          </div>
        </div>
      </div>
    `;
    },

    // 2. Hall
    renderHallView() {
        return `
      <div class="workspace-column">
        <div class="page page-wide">
          <div class="card">
            <div class="card-head">
              <div>
                <h1 class="card-title">${Locales.t('boardroomDirectory')}</h1>
                <p class="card-sub">${Locales.t('hallSub')}</p>
              </div>
              <div class="btn-group">
                <button class="btn-secondary btn-sm" id="btn-refresh-hall">↻ ${Locales.t('refreshRooms')}</button>
                ${API.isAdmin() ? `<button class="btn-primary btn-sm" id="btn-open-create-room">＋ ${Locales.t('requisitionBoardroom')}</button>` : ''}
              </div>
            </div>
            <div class="card-body">
              <div id="hall-rooms-container" class="col" style="gap:10px;">${this.loadingBlock()}</div>
            </div>
          </div>
        </div>
      </div>
    `;
    },

    renderHallList() {
        const container = document.getElementById('hall-rooms-container');
        if (!container) return;

        const rooms = this.state.hallRooms || [];
        if (rooms.length === 0) {
            container.innerHTML = `
        <div class="empty">
          <span class="empty-icon">🪑</span>
          <p>${Locales.t(API.isAdmin() ? 'noRoomsFound' : 'noRoomsWait')}</p>
          ${API.isAdmin() ? `<button class="btn-primary" id="btn-empty-create">＋ ${Locales.t('requisitionBoardroom')}</button>` : ''}
        </div>
      `;
            document.getElementById('btn-empty-create')?.addEventListener('click', () => this.openModal('createRoom'));
            return;
        }

        container.innerHTML = rooms.map(r => {
            const full = r.fullness >= r.maxSeats;
            return `
        <div class="room-item">
          <div style="min-width:0;">
            <div class="room-name">${esc(r.title)}</div>
            <div class="muted small">${esc(r.description || Locales.t('defaultRoomDesc'))}</div>
            <div class="room-meta">
              <span>👤 ${esc(r.host?.username || '—')}</span>
              <span>${Locales.t('seatsOccupied')}: <strong>${r.fullness} / ${r.maxSeats}</strong></span>
              <span>#${r.id}</span>
            </div>
          </div>
          <button class="btn-primary btn-join-room" data-room-id="${r.id}">${Locales.t('join')}</button>
        </div>
      `;
        }).join('');

        container.querySelectorAll('.btn-join-room').forEach(btn => {
            btn.addEventListener('click', () => this.showRoom(parseInt(btn.dataset.roomId, 10)));
        });
    },

    // 3. Room
    renderRoomView() {
        const room = this.state.roomData;
        if (!room) {
            return `<div class="workspace-column">${this.loadingBlock(Locales.t('roomLoading'))}</div>`;
        }

        const isEn = Locales.current === 'en';
        const isHost = room.host.id === API.user?.id;
        const allRoles = this.state.roleDirectory;
        const me = room.players.find(p => p.id === API.user?.id);
        const iAmReady = !!me?.isReady;
        const countOk = room.totalRolesCount === room.players.length;

        return `
      <div class="workspace-column">
        <div class="page page-wide">
          <div class="card">
            <div class="card-head">
              <div>
                <h1 class="card-title">${esc(room.title)}</h1>
                <p class="card-sub">${Locales.t('convenor')}: ${esc(room.host.username)} · ${Locales.t('roomCode')} #${room.id}</p>
              </div>
              <span class="badge-tag badge-info">${Locales.t('roomStatus')}</span>
            </div>

            <div class="card-body">
              <section>
                <div class="section-title">${Locales.t('rosterHeader')} · ${room.players.length} / ${room.maxSeats}</div>
                <div class="attendee-grid">
                  ${room.players.map(p => `
                    <div class="attendee">
                      ${this.avatar(p.username)}
                      <div style="min-width:0; flex:1;">
                        <div class="attendee-name">${esc(p.username)}${p.id === API.user?.id ? ` <span class="muted">(${Locales.t('youBadge')})</span>` : ''}</div>
                        <div class="attendee-meta">${p.isHost ? Locales.t('hostBadge') : Locales.t('memberBadge')}</div>
                      </div>
                      <span class="badge-tag ${p.isReady ? 'badge-ready' : 'badge-pending'}">${p.isReady ? Locales.t('statusReady') : Locales.t('statusPending')}</span>
                    </div>
                  `).join('')}
                </div>
              </section>

              <section>
                <div class="row-between" style="margin-bottom:8px;">
                  <div class="section-title" style="margin:0;">
                    ${Locales.t('rolePoolHeader')} · <span style="color:${countOk ? 'var(--success)' : 'var(--danger)'}">${room.totalRolesCount} / ${room.players.length}</span>
                  </div>
                  ${isHost ? `<button class="btn-secondary btn-sm" id="btn-clear-roles">${Locales.t('clearRoles')}</button>` : ''}
                </div>
                <p class="muted small" style="margin-bottom:10px;">${isHost ? Locales.t('rolePoolHelp') + ' ' : ''}${Locales.t('browseRolesHint')}</p>

                <div class="role-list">
                  ${allRoles.filter(role => isHost || (room.rolesPool[role.roleKey] || 0) > 0).map(role => {
            const count = room.rolesPool[role.roleKey] || 0;
            const name = role.name;
            const faction = role.teamName;
                      return `
                      <div class="role-row ${count > 0 ? 'has-count' : ''}">
                        <div class="row" style="min-width:0;">
                          <span style="font-size:18px;">${role.factionIndicator || ''}</span>
                          <div style="min-width:0;">
                            <div class="role-name role-inspect-btn" data-role-key="${esc(role.roleKey)}">${esc(name)}${role.isUnique ? ` <span class="badge-tag badge-neutral">${Locales.t('uniqueRoleBadge')}</span>` : ''}</div>
                            <div class="role-faction" style="color:${esc(role.factionColor)};">${esc(faction)}</div>
                          </div>
                        </div>
                        ${isHost ? `
                          <div class="stepper-qty">
                            <button class="btn-secondary btn-role-minus" data-role="${esc(role.roleKey)}" aria-label="−" ${count <= 0 ? 'disabled' : ''}>−</button>
                            <span class="qty">${count}</span>
                            <button class="btn-secondary btn-role-plus" data-role="${esc(role.roleKey)}" aria-label="+" ${role.isUnique && count >= 1 ? 'disabled' : ''}>+</button>
                          </div>
                        ` : `<span class="qty">${count}</span>`}
                      </div>
                    `;
        }).join('')}
                </div>
              </section>

              ${!room.isValid ? `
                <div class="callout callout-warn">
                  <strong>${Locales.t('cannotStartNotice')}</strong>
                  <ul>${room.validationErrors.map(err => `<li>${esc(err)}</li>`).join('')}</ul>
                </div>
              ` : ''}
            </div>

            <div class="card-foot">
              <button class="${iAmReady ? 'btn-secondary' : 'btn-success'} btn-lg" id="btn-toggle-ready">
                ${iAmReady ? '✓ ' + Locales.t('statusReady') + ' — ' + Locales.t('toggleNotReady') : Locales.t('toggleReady')}
              </button>
              <button class="btn-secondary btn-lg" id="btn-leave-room">${isHost ? Locales.t('closeRoom') : Locales.t('leaveRoom')}</button>
              ${isHost ? `
                <button class="btn-primary btn-lg" id="btn-convene-game" ${!room.isValid ? 'disabled' : ''}>▶ ${Locales.t('conveneGame')}</button>
              ` : `
                <span class="muted small">${this.T('waitingHost', { host: esc(room.host.username) })}</span>
              `}
            </div>
          </div>
        </div>
      </div>
    `;
    },

    // 4. Game
    renderGameView() {
        const gs = this.state.gameState;
        if (!gs) {
            return `<div class="workspace-column">${this.loadingBlock()}</div>`;
        }

        return `
      <div class="game-grid view-active-${this.state.mobileTab}">
        ${this.renderRosterColumn()}
        <main class="workspace-column">
          ${this.renderWorkspaceContent()}
        </main>
        ${this.renderCommsColumn()}
      </div>
    `;
    },

    renderRosterColumn() {
        const gs = this.state.gameState;
        const isEn = Locales.current === 'en';

        return `
      <aside class="roster-column">
        <div class="column-header">
          <span class="column-title">${Locales.t('rosterHeader')}</span>
          <span class="muted small">${this.T('activeCount', { n: gs.roster.filter(p => p.isAlive).length })}</span>
        </div>
        ${gs.showReadyProgress ? `<div class="muted small" style="padding:8px 16px;border-bottom:1px solid var(--border, #e4e7ec)"><strong>${Locales.t('readyProgress')}: ${gs.readyCount}/${gs.readyTotal}</strong></div>` : ''}
        <div class="roster-list">
          ${gs.roster.map(p => {
            const isSelf = p.id === gs.self.id;
            const roleName = p.revealedRoleName;
            const factionName = p.revealedFaction;
            const status = p.status;
            return `
              <div class="roster-card ${isSelf ? 'is-self' : ''} ${!p.isAlive ? 'is-dismissed' : ''}">
                <div class="roster-card-header">
                  <span class="roster-name">${esc(p.username)}${isSelf ? ` <span class="muted small">(${Locales.t('youBadge')})</span>` : ''}</span>
                  ${!p.isAlive
                    ? `<span class="badge-tag badge-dismissed">${Locales.t('dismissedStamp')}</span>`
                    : ''}
                </div>
                <div class="roster-role-info">
                  ${roleName ? `
                    <span class="roster-faction-marker" style="background:${esc(p.revealedFactionColor || '#98a2b3')};"></span>
                    <strong style="color:var(--text);">${esc(roleName)}</strong>
                    <span>${esc(factionName || '')}</span>
                  ` : `<span>${esc(status || Locales.t('hiddenRole'))}</span>`}
                </div>
              </div>
            `;
        }).join('')}
        </div>
      </aside>
    `;
    },

    // "Where are we / what should I do now" banner
    phaseTodoText(gs) {
        const self = gs.self;
        switch (gs.phase) {
            case 'Intro': return Locales.t('introTodo');
            case 'Overtime':
                if (!self.isAlive) return Locales.t('overtimeDismissed');
                if (!gs.overtimeAction || !gs.overtimeAction.canAct) return Locales.t('overtimeNoDuty');
                return Locales.t('overtimeTodo');
            case 'Morning': return Locales.t('morningTodo');
            case 'BoardMeeting': return self.isGeneralDirector ? Locales.t('boardTodoDirector') : Locales.t('boardTodoPlayer');
            case 'Evening': return Locales.t('eveningTodo');
            default: return '';
        }
    },

    renderPhaseBanner(gs) {
        if (gs.phase === 'EndGame') return '';
        const cycle = ['Overtime', 'Morning', 'BoardMeeting', 'Evening'];
        const idx = cycle.indexOf(gs.phase);
        const stepper = idx >= 0 ? `
      <div class="stepper" aria-label="phases">
        ${cycle.map((ph, i) => `
          <div class="step ${i < idx ? 'is-done' : ''} ${i === idx ? 'is-current' : ''}" title="${esc(Locales.t('phaseHint_' + ph))}">
            <span>${this.PHASE_ICONS[ph]}</span><span class="step-label">${Locales.t('phase_' + ph)}</span>
          </div>
        `).join('')}
      </div>
    ` : '';
        const todo = this.phaseTodoText(gs);
        return `
      <div class="phase-banner">
        ${stepper}
        ${todo ? `<div class="todo"><span class="todo-icon">👉</span><span>${esc(todo)}</span></div>` : ''}
      </div>
    `;
    },

    renderWorkspaceContent() {
        const gs = this.state.gameState;
        let body;
        switch (gs.phase) {
            case 'Intro': body = this.renderIntroWorkspace(); break;
            case 'Overtime': body = this.renderOvertimeWorkspace(); break;
            case 'Morning': body = this.renderMorningWorkspace(); break;
            case 'BoardMeeting': body = this.renderBoardMeetingWorkspace(); break;
            case 'Evening': body = this.renderEveningWorkspace(); break;
            case 'EndGame': body = this.renderEndGameWorkspace(); break;
            default: body = this.loadingBlock();
        }
        return `<div class="page ${gs.phase === 'EndGame' ? 'page-wide' : ''}">${this.renderPhaseBanner(gs)}${body}</div>`;
    },

    newsList(items, isEn, privateStyle) {
        return items.map(n => `
      <div class="feed-item">
        <div class="feed-item-header">
          <span class="feed-category ${privateStyle ? 'is-private' : ''}">${esc(privateStyle ? Locales.t('confidentialMemo') : (n.category || Locales.t('publicTag')))}</span>
          <span class="feed-timestamp">${esc(n.timestamp)}</span>
        </div>
        <p class="feed-message">${esc(n.message)}</p>
      </div>
    `).join('');
    },

    renderIntroWorkspace() {
        const gs = this.state.gameState;
        const isEn = Locales.current === 'en';
        const self = gs.self;
        const alreadyReady = !!gs.roster.find(p => p.id === self.id)?.isReady;

        return `
      <div class="card dossier-card">
        <div class="dossier-portrait-frame">
          ${RolePortraits.getPortraitSvg(self.portraitKey, self.factionColor)}
        </div>
        <div class="dossier-details">
          <div class="dossier-title-line">
            <div>
              <div class="dossier-section-header">${Locales.t('yourRole')}</div>
              <h2 class="dossier-role-title">${esc(self.roleName)}</h2>
            </div>
            <span class="dossier-faction-tag" style="background:${esc(self.factionColor)};">${esc(self.faction)}</span>
          </div>

          <div>
            <div class="dossier-section-header">${Locales.t('responsibilities')}</div>
            <p class="dossier-text">${esc(self.description)}</p>
          </div>

          <div>
            <div class="dossier-section-header">${Locales.t('nightAbility')}</div>
            <p class="dossier-text"><strong>${esc(self.ability)}</strong></p>
          </div>

          ${self.usageLimits ? `<div class="callout callout-info small">${esc(self.usageLimits)}</div>` : ''}

          <div style="margin-top:auto;">
            <button class="btn-primary btn-lg btn-block" id="btn-intro-ready" ${alreadyReady ? 'disabled' : ''}>
              ${alreadyReady ? '✓ ' + Locales.t('youAreReady') : Locales.t('confirmAttendance')}
            </button>
          </div>
        </div>
      </div>
    `;
    },

    // Ammo / usage limit callout + confidential reports(e.g. the Auditor's report arrives here, on the next shift)
    overtimeExtras(gs, isEn) {
        const self = gs.self;
        const reports = gs.confidentialReports || [];
        return `
      ${self.usageLimits ? `<div class="callout callout-info small">${esc(self.usageLimits)}</div>` : ''}
      ${reports.length ? `
        <section>
          <div class="section-title">🔒 ${Locales.t('confidentialReportsTitle')}</div>
          ${this.newsList(reports, isEn, true)}
        </section>` : ''}
    `;
    },

    renderOvertimeWorkspace() {
        const gs = this.state.gameState;
        const isEn = Locales.current === 'en';
        const action = gs.overtimeAction;
        const self = gs.self;
        const roleName = self.roleName;

        if (!self.isAlive) {
            return `
        <div class="card">
          <div class="card-body">
            <h2 class="card-title">${Locales.t('overtimeDismissed')}</h2>
            <p class="muted">${Locales.t('overtimeDismissedText')}</p>
          </div>
        </div>
      `;
        }

        if (!action || !action.canAct) {
            return `
        <div class="card">
          <div class="card-body">
            <div class="row-between">
              <h2 class="card-title">${Locales.t('overtimeNoDuty')}</h2>
              <span class="badge-tag badge-neutral">${Locales.t('restNight')}</span>
            </div>
            <p class="muted">${this.T('overtimeNoDutyText', { role: esc(roleName) })}</p>
            ${this.overtimeExtras(gs, isEn)}
            ${!self.isGeneralDirector ? `
              <button class="btn-primary btn-lg btn-block" id="btn-overtime-ready" ${action?.isReady ? 'disabled' : ''}>
                ${action?.isReady ? '✓ ' + Locales.t('statusReady') + ' — ' + Locales.t('waitingColleagues') : Locales.t('confirmReadiness')}
              </button>
            ` : ''}
          </div>
        </div>
      `;
        }

        const t1Label = action.target1Label;
        const t2Label = action.target2Label;
        const sel = this.state.sel || [null, null];

        const picker = (group, label, targets, placeholder) => `
      <div class="field">
        <label>${esc(label || placeholder)}</label>
        <div class="target-grid" data-group="${group}">
          ${targets.map(t => `
            <button type="button" class="target-chip ${sel[group] == t.id ? 'is-selected' : ''}" data-group="${group}" data-id="${t.id}">
              ${this.avatar(t.name)}<span>${esc(t.name)}</span>
            </button>
          `).join('')}
        </div>
      </div>
    `;

        return `
      <div class="card">
        <div class="card-head">
          <div>
            <h2 class="card-title">${Locales.t('overtimeTitle')}</h2>
            <p class="card-sub">${esc(roleName)}</p>
          </div>
          <span class="badge-tag badge-info">${Locales.t('activeDuty')}</span>
        </div>

        <div class="card-body action-box">
          <div class="callout">${esc(self.ability)}</div>
          ${this.overtimeExtras(gs, isEn)}

          ${picker(0, t1Label, action.eligibleTargets1 || [], Locales.t('chooseColleague'))}
          ${t2Label ? picker(1, t2Label, action.eligibleTargets2 || [], Locales.t('chooseSecond')) : ''}

          <div class="callout callout-success small">
            <strong>${Locales.t('yourChoice')}:</strong> <span id="review-selection-text">${this.selectionSummary()}</span>
          </div>
        </div>

        <div class="card-foot">
          <button class="btn-secondary" id="btn-overtime-skip">${Locales.t('skipOvertime')}</button>
          <div class="btn-group">
            <button class="btn-primary" id="btn-submit-action">${Locales.t('submitOvertime')}</button>
            <button class="btn-success" id="btn-overtime-ready" ${action.isReady ? 'disabled' : ''}>
              ${action.isReady ? '✓ ' + Locales.t('statusReady') : Locales.t('confirmReadiness')}
            </button>
          </div>
        </div>
      </div>
    `;
    },

    selectionSummary() {
        const gs = this.state.gameState;
        const sel = (this.state.sel || []).filter(Boolean);
        if (!sel.length) return esc(Locales.t('noTargetsSelected'));
        return sel.map(id => esc(gs?.roster?.find(p => p.id == id)?.username || '#' + id)).join(' → ');
    },

    renderMorningWorkspace() {
        const gs = this.state.gameState;
        const isEn = Locales.current === 'en';
        const isDirector = gs.self.isGeneralDirector;
        const news = gs.publicNews || [];
        const reports = gs.confidentialReports || [];

        return `
      <div class="card">
        <div class="card-head">
          <div>
            <h2 class="card-title">${Locales.t('phase_Morning')}</h2>
            <p class="card-sub">${Locales.t('round')} ${esc(gs.fiscalTurn)}</p>
          </div>
        </div>
        <div class="card-body">
          <section>
            <div class="section-title">${Locales.t('morningNewsTitle')}</div>
            ${news.length ? this.newsList(news, isEn, false) : `<p class="muted">${Locales.t('noMorningNews')}</p>`}
          </section>
          <hr class="divider">
          <section>
            <div class="section-title">🔒 ${Locales.t('confidentialReportsTitle')}</div>
            ${reports.length ? this.newsList(reports, isEn, true) : `<p class="muted">${Locales.t('noConfidentialReports')}</p>`}
          </section>
        </div>
        <div class="card-foot">
          ${isDirector
                ? `<button class="btn-danger btn-lg btn-block" id="btn-convene-board">${Locales.t('conveneBoardButton')}</button>`
                : `<span class="muted">${Locales.t('awaitingDirectorMeeting')}</span>`}
        </div>
      </div>
    `;
    },

    renderBoardMeetingWorkspace() {
        const gs = this.state.gameState;
        const isEn = Locales.current === 'en';
        const bm = gs.boardMeeting;
        const isDirector = gs.self.isGeneralDirector;
        const candidates = bm?.candidatesForFiring || [];
        const hasCandidates = candidates.length > 0;
        const news = gs.publicNews || [];
        const reports = gs.confidentialReports || [];

        return `
      <div class="card">
        <div class="card-head">
          <div>
            <h2 class="card-title">${Locales.t('boardAgendaTitle')}</h2>
            <p class="card-sub">${Locales.t('round')} ${esc(gs.fiscalTurn)}</p>
          </div>
          <span class="badge-tag ${hasCandidates ? 'badge-dismissed' : 'badge-info'}">${hasCandidates ? Locales.t('dismissalReview') : Locales.t('routineDebate')}</span>
        </div>
        <div class="card-body">
          <section>
            <div class="section-title">${Locales.t('candidatesListTitle')}</div>
            ${hasCandidates ? `
              <div class="col" style="gap:6px;">
                ${candidates.map(c => `
                  <div class="candidate">
                    <span>${esc(c.name)}</span>
                    <span class="badge-tag badge-dismissed">${bm.selectedCandidate === c.id ? Locales.t('selectedForDismissal') : Locales.t('nominatedForDismissal')}</span>
                  </div>
                `).join('')}
              </div>
            ` : `<div class="callout">${Locales.t('noCandidatesText')}</div>`}
          </section>

          ${isDirector ? `
            <section class="callout callout-danger col" style="gap:14px;">
              <div class="row-between">
                <strong>${Locales.t('directorExecutivePowers')}</strong>
                <span class="small">${Locales.t('remainingVetoes')}: <strong>${bm.vetoCount} / 2</strong>${bm.vetoUsed ? ` · ${Locales.t('vetoActive')}` : ''}</span>
              </div>
              <div class="field">
                <label for="select-director-candidate">${Locales.t('selectEmployeeDismissal')}</label>
                <select class="form-select" id="select-director-candidate">
                  <option value="">${Locales.t('chooseCandidate')}</option>
                  ${(bm.vetoUsed || !hasCandidates ? gs.roster.filter(p => p.isAlive && p.id !== gs.self.id) : candidates).map(c => `
                    <option value="${c.id}" ${this.state.directorSelectedCandidate == c.id ? 'selected' : ''}>${esc(c.username || c.name)}</option>
                  `).join('')}
                </select>
              </div>
              <div class="action-buttons-row">
                <div class="btn-group">
                  <button class="btn-secondary" id="btn-director-veto" ${bm.vetoCount <= 0 || bm.vetoUsed ? 'disabled' : ''}>${Locales.t('useVetoButton')}</button>
                  ${bm.canSkipTurn ? `<button class="btn-secondary" id="btn-director-skip">${Locales.t('skipBoardButton')}</button>` : ''}
                </div>
                <button class="btn-danger" id="btn-director-fire">${Locales.t('fireCandidateButton')}</button>
              </div>
            </section>
          ` : `<div class="callout callout-info">💬 ${Locales.t('floorOpen')}</div>`}
        </div>
      </div>

      <div class="card">
        <div class="card-head">
          <div>
            <h2 class="card-title">${Locales.t('morningInfoTitle')}</h2>
          </div>
        </div>
        <div class="card-body">
          <section>
            <div class="section-title">${Locales.t('morningNewsTitle')}</div>
            ${news.length ? this.newsList(news, isEn, false) : `<p class="muted">${Locales.t('noMorningNews')}</p>`}
          </section>
          <hr class="divider">
          <section>
            <div class="section-title">🔒 ${Locales.t('confidentialReportsTitle')}</div>
            ${reports.length ? this.newsList(reports, isEn, true) : `<p class="muted">${Locales.t('noConfidentialReports')}</p>`}
          </section>
        </div>
      </div>
    `;
    },

    renderEveningWorkspace() {
        const gs = this.state.gameState;
        const isEn = Locales.current === 'en';
        const ev = gs.evening;

        return `
      <div class="card dossier-card verdict-card">
        <div class="dossier-portrait-frame">
          ${RolePortraits.getPortraitSvg(ev.dismissedRoleKey, ev.dismissedFactionColor)}
          <span class="badge-tag badge-dismissed">${Locales.t('dismissedStamp')}</span>
        </div>
        <div class="dossier-details">
          <div class="dossier-title-line">
            <div>
              <div class="dossier-section-header" style="color:var(--danger);">${Locales.t('dismissalOrderTitle')}</div>
              <h2 class="dossier-role-title">${esc(ev.dismissedEmployeeName)}</h2>
            </div>
            <span class="dossier-faction-tag" style="background:${esc(ev.dismissedFactionColor)};">${esc(ev.dismissedFaction)}</span>
          </div>

          <div>
            <div class="dossier-section-header">${Locales.t('revealedRoleLabel')}</div>
            <p class="dossier-text" style="font-size:20px; font-weight:700;">${esc(ev.dismissedRoleName)}</p>
          </div>

          <p class="muted">${Locales.t('eveningDecree')}</p>

          <div style="margin-top:auto;">
            ${ev.canConfirmDismissal
                ? `<button class="btn-primary btn-lg btn-block" id="btn-evening-finish">${Locales.t('finalizeDismissal')}</button>`
                : `<span class="muted small">${Locales.t('eveningWaiting')}</span>`}
          </div>
        </div>
      </div>
    `;
    },

    renderEndGameWorkspace() {
        const gs = this.state.gameState;
        const isEn = Locales.current === 'en';
        const eg = gs.endGame;
        const winner = eg.winnerTitle;

        return `
      <div class="winner-banner" style="background:${esc(eg.winnerColor)};">
        <p>🏁 ${Locales.t('gameOverTitle')}</p>
        <h1>${esc(winner)}</h1>
      </div>

      <div class="card">
        <div class="card-body">
          <section>
            <div class="section-title">${Locales.t('personnelRegisterTitle')}</div>
            <div class="table-wrap">
              <table class="data">
                <thead><tr>
                  <th>${Locales.t('colEmployee')}</th><th>${Locales.t('colStatus')}</th><th>${Locales.t('colRole')}</th><th>${Locales.t('colFaction')}</th>
                </tr></thead>
                <tbody>
                  ${eg.personnelRegister.map(p => `
                    <tr>
                      <td><strong>${esc(p.username)}</strong></td>
                      <td><span class="badge-tag ${p.isAlive ? 'badge-ready' : 'badge-dismissed'}">${p.isAlive ? Locales.t('survived') : Locales.t('firedStatus')}</span></td>
                      <td>${esc(p.roleName)}</td>
                      <td><strong style="color:${esc(p.factionColor)};">${esc(p.faction)}</strong></td>
                    </tr>
                  `).join('')}
                </tbody>
              </table>
            </div>
          </section>

          ${eg.turnHistory?.length ? `
            <section>
              <div class="section-title">${Locales.t('turnHistoryTitle')}</div>
              <div class="table-wrap">
                <table class="data">
                  <thead><tr><th>${Locales.t('colTurn')}</th><th>${Locales.t('colBoard')}</th><th>${Locales.t('colNight')}</th></tr></thead>
                  <tbody>
                    ${eg.turnHistory.map(round => `
                      <tr>
                        <td><strong>${esc(round.turn)}</strong></td>
                        <td>${round.firedPlayerName
                ? `${Locales.t('historyDismissed')}: ${esc(round.firedPlayerName)}`
                : (round.candidatesForFiring?.length ? `${Locales.t('historyCandidates')}: ${round.candidatesForFiring.map(esc).join(', ')}` : Locales.t('historyNoDismissal'))}</td>
                        <td>${round.overtimeActionsSummary?.length ? round.overtimeActionsSummary.map(esc).join('<br>') : Locales.t('historyNoNight')}</td>
                      </tr>
                    `).join('')}
                  </tbody>
                </table>
              </div>
            </section>
          ` : ''}
        </div>
        <div class="card-foot" style="justify-content:center;">
          <button class="btn-primary btn-lg" id="btn-end-game-hall">${Locales.t('playAgain')}</button>
        </div>
      </div>
    `;
    },

    // Chat column
    renderCommsColumn() {
        const gs = this.state.gameState;
        const isEn = Locales.current === 'en';
        const scopes = gs.availableChatScopes || [];
        const activeScope = scopes.find(s => s.scope === this.state.activeChatScope) || scopes[0];

        return `
      <aside class="comms-column">
        <div class="comms-tabs-bar">
          ${scopes.map(s => `
            <div class="comms-tab ${s.scope === this.state.activeChatScope ? 'active' : ''}" data-scope="${esc(s.scope)}">${esc(s.label)}</div>
          `).join('')}
        </div>

        <div class="audience-header-label">
          <span>${esc(activeScope?.audienceBadge)}</span>
          ${!activeScope?.canWrite ? `<span class="badge-tag badge-neutral">🔒 ${Locales.t('locked')}</span>` : ''}
        </div>

        <div class="chat-messages-container" id="chat-messages-container"></div>

        <form class="chat-input-bar" id="form-chat" autocomplete="off">
          <input class="chat-input" id="chat-input" maxlength="500" placeholder="${esc(activeScope?.canWrite ? Locales.t('typeMessage') : Locales.t('lockedChannel'))}" ${!activeScope?.canWrite ? 'disabled' : ''} />
          <button class="chat-send-btn" type="submit" ${!activeScope?.canWrite ? 'disabled' : ''}>${Locales.t('sendChat')}</button>
        </form>
      </aside>
    `;
    },

    renderChatMessages() {
        const container = document.getElementById('chat-messages-container');
        if (!container) return;

        const messages = this.state.chatMessages[this.state.activeChatScope] || [];
        if (messages.length === 0) {
            container.innerHTML = `<div class="chat-empty">💬<br>${Locales.t('noMessagesYet')}</div>`;
            return;
        }

        const me = API.user?.username;
        container.innerHTML = messages.map(m => `
      <div class="chat-message-bubble ${m.senderName === me ? 'is-own' : ''}">
        <div class="chat-meta">
          <span class="chat-sender">${esc(m.senderName)}</span>
          <span class="chat-time">${esc(m.timestamp)}</span>
        </div>
        <p class="chat-text">${esc(m.content)}</p>
      </div>
    `).join('');

        container.scrollTop = container.scrollHeight;
    },

    renderMobileNav() {
        const current = this.state.mobileTab;
        const btn = (tab, ico, label) => `
      <button class="mobile-tab-btn ${current === tab ? 'active' : ''}" data-tab="${tab}">
        <span class="ico">${ico}</span><span>${label}</span>
      </button>`;
        return `
      <nav class="mobile-nav-bar">
        ${btn('workspace', '🎮', Locales.t('tabWorkspace'))}
        ${btn('roster', '👥', Locales.t('tabRoster'))}
        ${btn('comms', '💬', Locales.t('tabComms'))}
      </nav>
    `;
    },

    // Modals
    renderModal() {
        if (!this.state.activeModal) return '';
        const isEn = Locales.current === 'en';
        const shell = (title, body, footer, extra = '', dialogStyle = '') => `
      <div class="modal-overlay" id="modal-overlay">
        <div class="modal-dialog ${extra}" role="dialog" aria-modal="true" style="${dialogStyle}">
          <div class="modal-header">
            <span class="modal-title">${title}</span>
            <button class="btn-utility" id="btn-close-modal" aria-label="${esc(Locales.t('close'))}">✕</button>
          </div>
          ${body}
          ${footer || ''}
        </div>
      </div>`;

        switch (this.state.activeModal) {
            case 'createRoom':
                return shell(Locales.t('requisitionBoardroom'), `
          <div class="modal-body">
            <form id="form-create-room" class="col">
              <div class="field">
                <label for="create-room-title">${Locales.t('roomTitle')}</label>
                <input class="form-input" id="create-room-title" required placeholder="${esc(Locales.t('roomTitlePlaceholder'))}" />
              </div>
              <div class="field">
                <label for="create-room-desc">${Locales.t('roomDescription')}</label>
                <input class="form-input" id="create-room-desc" placeholder="${esc(Locales.t('roomDescriptionPlaceholder'))}" />
              </div>
              <div class="field">
                <label for="create-room-seats">${Locales.t('roomSeats')}</label>
                <input class="form-input" id="create-room-seats" type="number" min="2" max="25" value="6" required />
              </div>
              <div class="modal-footer" style="padding:6px 0 0; border:0;">
                <button type="button" class="btn-secondary" id="btn-cancel-modal">${Locales.t('cancel')}</button>
                <button type="submit" class="btn-primary">${Locales.t('createRoom')}</button>
              </div>
            </form>
          </div>`);

            case 'roleDirectory': {
                let roles = this.state.roleDirectory || [];
                const roomNow = this.state.roomData;
                const gsNow = this.state.gameState;
                const amHost = this.state.currentScreen === 'game' ? !!gsNow?.isRoomHost : roomNow?.host?.id === API.user?.id;
                if (!amHost) {
                    if (this.state.currentScreen === 'game' && gsNow?.rolesInGame) {
                        roles = roles.filter(r => gsNow.rolesInGame.includes(r.roleKey));
                    } else if (this.state.currentScreen === 'room' && roomNow?.rolesPool) {
                        roles = roles.filter(r => (roomNow.rolesPool[r.roleKey] || 0) > 0);
                    }
                }
                return shell(Locales.t('roleDirectoryTitle'), `
                    <div class="modal-body">
                      <div class="role-grid">
                        ${roles.map(r => `
                          <div class="role-card">
                            ${RolePortraits.photoHtml(r.roleKey)}
                            <div class="row-between" style="align-items:flex-start;">
                              <h4>${esc(r.name)}</h4>
                              <span class="dossier-faction-tag" style="background:${esc(r.factionColor)};">${esc(r.teamName)}</span>
                            </div>
                            <p>${esc(r.description)}</p>
                            <div class="ability"><strong>${Locales.t('abilityLabel')}:</strong> ${esc(r.ability)}</div>
                          </div>
                        `).join('')}
                      </div>
                    </div>`,
                    `<div class="modal-footer"><button class="btn-secondary" id="btn-close-modal-footer">${Locales.t('close')}</button></div>`,
                    '', 'max-width:860px;');
            }

            case 'dossier': {
                const self = this.state.gameState?.self;
                if (!self) return '';
                return shell(Locales.t('myDossier'), `
          <div class="modal-body" style="padding:0;">
            <div class="dossier-card" style="box-shadow:none;">
              <div class="dossier-portrait-frame">${RolePortraits.getPortraitSvg(self.portraitKey, self.factionColor)}</div>
              <div class="dossier-details">
                <h2 class="dossier-role-title">${esc(self.roleName)}</h2>
                <span class="dossier-faction-tag" style="background:${esc(self.factionColor)}; width:fit-content;">${esc(self.faction)}</span>
                <p class="dossier-text">${esc(self.description)}</p>
                <div>
                  <div class="dossier-section-header">${Locales.t('authority')}</div>
                  <p class="dossier-text"><strong>${esc(self.ability)}</strong></p>
                </div>
              </div>
            </div>
          </div>`,
                    `<div class="modal-footer"><button class="btn-secondary" id="btn-close-modal-footer">${Locales.t('close')}</button></div>`,
                    '', 'max-width:680px;');
            }

            case 'confirmFire': {
                const candidateId = this.state.directorSelectedCandidate;
                const p = this.state.gameState?.roster?.find(x => x.id == candidateId);
                const name = p?.username || `#${candidateId}`;
                return shell(Locales.t('confirmDismissalDialog'), `
          <div class="modal-body">
            <p style="font-size:17px;">${Locales.t('playerToFire')}: <strong style="color:var(--danger);">${esc(name)}</strong></p>
            <p class="muted">${Locales.t('confirmDismissalPrompt')}</p>
          </div>`,
                    `<div class="modal-footer">
            <button class="btn-secondary" id="btn-cancel-modal">${Locales.t('cancel')}</button>
            <button class="btn-danger" id="btn-confirm-fire-final">${Locales.t('confirmFire')}</button>
          </div>`, 'modal-danger');
            }

            case 'profile':
                return shell(Locales.t('account'), `
          <div class="modal-body">
            <div id="prof-main" class="col" style="gap:16px">
              <div class="row" style="gap:16px;align-items:center">
                ${this.avatarHtml(API.user.id, API.user.username, 'avatar-lg')}
                <div class="col" style="gap:8px">
                  <button class="btn-secondary" id="btn-av-pick">${isEn ? 'Upload photo' : 'Загрузить фото'}</button>
                  <button class="btn-secondary" id="btn-av-del">${isEn ? 'Remove photo' : 'Удалить фото'}</button>
                  <input type="file" id="av-file" accept="image/*" hidden>
                </div>
              </div>
                <div class="field"><label>${Locales.t('login')}${API.isAdmin() ? ' · HOST' : ''}</label>
                <input class="form-input" value="${esc(this.state.me?.login ?? (API.isAdmin() ? API.user.username : ''))}" disabled></div>
              <div class="field"><label for="prof-nick">${Locales.t('username')}</label>
                <div class="row" style="gap:8px"><input class="form-input grow" id="prof-nick" maxlength="24" value="${esc(this.state.me?.nickname ?? API.user.username)}">
                <button class="btn-primary" id="btn-nick-save">${Locales.t('save')}</button></div></div>
              ${this.statsHtml(isEn)}
            </div>
            <div id="prof-crop" class="col" style="gap:12px;align-items:center" hidden>
              <canvas id="crop-cv" width="320" height="320" class="crop-cv"></canvas>
              <input type="range" id="crop-zoom" min="1" max="4" step="0.01" value="1" style="width:100%">
              <p class="muted small">${Locales.t('cropHelp')}</p>
              <div class="row" style="gap:8px"><button class="btn-secondary" id="btn-crop-cancel">${Locales.t('cancel')}</button>
              <button class="btn-primary" id="btn-crop-save">${Locales.t('cropSave')}</button></div>
            </div>
          </div>`, '');
            case 'confirmCloseRoom':
                return shell(Locales.t('confirmCloseRoomTitle'), `
          <div class="modal-body"><p class="muted">${Locales.t('confirmCloseRoomPrompt')}</p></div>`,
                    `<div class="modal-footer">
            <button class="btn-secondary" id="btn-cancel-modal">${Locales.t('cancel')}</button>
            <button class="btn-danger" id="btn-confirm-close-room">${Locales.t('closeRoom')}</button>
          </div>`, 'modal-danger');
            case 'confirmEndGame':
                return shell(Locales.t('confirmEndGameTitle'), `
          <div class="modal-body"><p class="muted">${Locales.t('confirmEndGamePrompt')}</p></div>`,
                    `<div class="modal-footer">
            <button class="btn-secondary" id="btn-cancel-modal">${Locales.t('cancel')}</button>
            <button class="btn-danger" id="btn-confirm-end-game">${Locales.t('endGameEarly')}</button>
          </div>`, 'modal-danger');
            case 'confirmVeto':
                return shell(Locales.t('confirmVetoDialog'), `
          <div class="modal-body"><p class="muted">${Locales.t('confirmVetoPrompt')}</p></div>`,
                    `<div class="modal-footer">
            <button class="btn-secondary" id="btn-cancel-modal">${Locales.t('cancel')}</button>
            <button class="btn-danger" id="btn-confirm-veto-final">${Locales.t('confirmVeto')}</button>
          </div>`, 'modal-danger');
        }
        return '';
    },

    statsHtml(isEn) {
        const st = this.state.stats;
        if (!st) return '';
        const roleName = (k) => { const r = (this.state.roleDirectory || []).find(x => x.roleKey === k); return r ? r.name : k; };
        const FN = { CORPORATION: 'Corporation', SYNDICATE: 'Syndicate', STARTUP: 'Startup', OUTSOURCE: 'Outsource', SINGLES: 'Independent' };
        const fn = (k) => FN[k] ? Locales.t('faction_' + FN[k]) : k;
        const pct = (w, g) => g ? Math.round(100 * w / g) + '%' : '—';
        const RES = { 1: [Locales.t('gameResultWin'), 'var(--success)'], 0: [Locales.t('gameResultLoss'), 'var(--danger)'], 2: [Locales.t('gameResultDraw'), 'var(--text-muted)'] };
        const tile = (v, l) => `<div class="stat-tile"><b>${v}</b><span>${l}</span></div>`;
        if (!st.total) return `<div class="field"><label>${Locales.t('statistics')}</label><p class="muted small">${Locales.t('noFinishedGames')}</p></div>`;
        return `
      <div class="field"><label>${Locales.t('statistics')}</label>
        <div class="stat-grid">${tile(st.total, Locales.t('games'))}${tile(st.wins, Locales.t('wins'))}${tile(pct(st.wins, st.total), Locales.t('winRate'))}${tile(st.survived, Locales.t('notFired'))}</div>
        <table class="stat-table"><thead><tr><th>${Locales.t('faction')}</th><th>${Locales.t('gamesShort')}</th><th>${Locales.t('winsShort')}</th></tr></thead><tbody>
          ${st.byFaction.map(f => `<tr><td>${esc(fn(f.faction))}</td><td>${f.games}</td><td>${f.wins}(${pct(f.wins, f.games)})</td></tr>`).join('')}
        </tbody></table>
        <table class="stat-table"><thead><tr><th>${Locales.t('favouriteRoles')}</th><th>${Locales.t('gamesShort')}</th><th>${Locales.t('winsShort')}</th></tr></thead><tbody>
          ${st.topRoles.map(r => `<tr><td>${esc(roleName(r.roleKey))}</td><td>${r.games}</td><td>${r.wins}(${pct(r.wins, r.games)})</td></tr>`).join('')}
        </tbody></table>
        <table class="stat-table"><thead><tr><th>${Locales.t('recentGames')}</th><th>${Locales.t('colRole')}</th><th></th></tr></thead><tbody>
          ${st.recent.map(g => `<tr><td>${esc(new Date(g.playedAt * 1000).toLocaleDateString(Locales.t('dayLocale')))} · ${g.players} ${Locales.t('playersShort')}</td><td>${esc(roleName(g.roleKey))}</td><td style="color:${RES[g.result][1]};font-weight:600">${RES[g.result][0]}</td></tr>`).join('')}
        </tbody></table>
      </div>`;
    },

    avatarHtml(id, name, cls) {
        const ch = esc((name || '?').trim().charAt(0).toUpperCase());
        return `<span class="avatar ${cls}"><span class="avatar-ph">${ch}</span><img src="${API.avatarUrl(id)}" alt="" onerror="this.remove()"></span>`;
    },

    bindProfileModal() {
        if (this.state.activeModal !== 'profile') return;
        const $ = (id) => document.getElementById(id), isEn = Locales.current === 'en', V = 320;
        const cv = $('crop-cv'), cx = cv.getContext('2d');
        let img = null, base = 1, s = 1, ox = 0, oy = 0, drag = null;
        const draw = () => {
            ox = Math.min(0, Math.max(V - img.width * base * s, ox));
            oy = Math.min(0, Math.max(V - img.height * base * s, oy));
            cx.fillStyle = '#fff'; cx.fillRect(0, 0, V, V);
            cx.drawImage(img, ox, oy, img.width * base * s, img.height * base * s);
        };
        $('btn-av-pick').onclick = () => $('av-file').click();
        $('av-file').onchange = (e) => {
            const f = e.target.files[0]; if (!f) return;
            const url = URL.createObjectURL(f), im = new Image();
            im.onload = () => {
                img = im; base = V / Math.min(im.width, im.height); s = 1;
                ox = (V - im.width * base) / 2; oy = (V - im.height * base) / 2;
                $('prof-main').hidden = true; $('prof-crop').hidden = false; $('crop-zoom').value = 1;
                draw(); URL.revokeObjectURL(url);
            };
            im.onerror = () => this.showToast(Locales.t('imageOpenError'), true);
            im.src = url;
        };
        cv.onpointerdown = (e) => { drag = { x: e.clientX, y: e.clientY, ox, oy }; cv.setPointerCapture(e.pointerId); };
        cv.onpointermove = (e) => {
            if (!drag || !img) return;
            const k = V / cv.getBoundingClientRect().width;
            ox = drag.ox + (e.clientX - drag.x) * k; oy = drag.oy + (e.clientY - drag.y) * k; draw();
        };
        cv.onpointerup = () => { drag = null; };
        $('crop-zoom').oninput = (e) => {
            const ns = +e.target.value, c = V / 2;
            ox = c - (c - ox) * ns / s; oy = c - (c - oy) * ns / s; s = ns; draw();
        };
        $('btn-crop-cancel').onclick = () => this.openModal('profile');
        $('btn-crop-save').onclick = async () => {
            const out = document.createElement('canvas'); out.width = out.height = 512;
            const o = out.getContext('2d'), k = 512 / V;
            o.imageSmoothingQuality = 'high'; o.fillStyle = '#fff'; o.fillRect(0, 0, 512, 512);
            o.drawImage(img, ox * k, oy * k, img.width * base * s * k, img.height * base * s * k);
            const toBlob = (t, q) => new Promise(r => out.toBlob(r, t, q));
            let blob = await toBlob('image/webp', 0.82);
            if (!blob || blob.type !== 'image/webp') blob = await toBlob('image/jpeg', 0.85);
            try {
                await API.uploadAvatar(blob);
                this.showToast(Locales.t('photoSaved'));
                this.openModal('profile');
            } catch (err) { this.showToast(err.message, true); }
        };
        $('btn-av-del').onclick = async () => {
            try { await API.deleteAvatar(); this.openModal('profile'); } catch (err) { this.showToast(err.message, true); }
        };
        $('btn-nick-save').onclick = async () => {
            try {
                await API.changeNickname($('prof-nick').value);
                this.showToast(Locales.t('nicknameSaved'));
                this.openModal('profile');
            } catch (err) { this.showToast(err.message, true); }
        };
    },

    async openModal(modalName) {
        if (modalName === 'profile') {
            try { this.state.me = await API.request('/api/profile/me'); } catch (e) { /* offline: show cached nickname */ }
            try { this.state.stats = await API.request('/api/profile/stats'); } catch (e) { this.state.stats = null; }
            if (!this.state.roleDirectory?.length) { try { this.state.roleDirectory = await API.getRoleDirectory(); } catch (e) { } }
        }
        this.state.activeModal = modalName;
        this.render();
    },

    closeModal() {
        this.state.activeModal = null;
        this.render();
    },

    // Attach DOM Event Listeners
    attachDomEvents() {
        // Header
        document.getElementById('btn-toggle-lang')?.addEventListener('click', () => this.toggleLanguage());
        document.getElementById('btn-profile')?.addEventListener('click', () => this.openModal('profile'));
        this.bindProfileModal();
        document.getElementById('btn-browse-roles')?.addEventListener('click', () => this.openModal('roleDirectory'));
        document.getElementById('btn-toggle-dossier')?.addEventListener('click', () => this.openModal('dossier'));
        document.getElementById('btn-sign-out')?.addEventListener('click', () => {
            API.clearAuth();
            this.showAuth();
        });

        // Mobile Navigation
        document.querySelectorAll('.mobile-tab-btn').forEach(btn => {
            btn.addEventListener('click', () => {
                this.setMobileTab(btn.dataset.tab);
            });
        });

        // Modal Close
        document.getElementById('btn-close-modal')?.addEventListener('click', () => this.closeModal());
        document.getElementById('btn-close-modal-footer')?.addEventListener('click', () => this.closeModal());
        document.getElementById('btn-cancel-modal')?.addEventListener('click', () => this.closeModal());

        // Auth screen events
        document.getElementById('form-auth')?.addEventListener('submit', async (e) => {
            e.preventDefault();
            const u = document.getElementById('auth-username').value;
            const p = document.getElementById('auth-password').value;
            try {
                await API.signIn(u, p);
                this.showHall();
            } catch (err) {
                this.showToast(err.message, true);
            }
        });

        document.querySelectorAll('.auth-tab').forEach(t => t.addEventListener('click', () => {
            document.querySelectorAll('.auth-tab').forEach(x => x.classList.toggle('active', x === t));
            document.getElementById('form-auth').className = 'col mode-' + t.dataset.mode;
        }));

        document.getElementById('btn-submit-signup')?.addEventListener('click', async () => {
            const u = document.getElementById('auth-username').value;
            const p = document.getElementById('auth-password').value;
            if (!/^\d{5}$/.test(document.getElementById('auth-invite').value.trim())) {
                this.showToast(Locales.t('inviteCodeLengthError'), true);
                return;
            }
            if (p !== document.getElementById('auth-password2').value) {
                this.showToast(Locales.t('passwordMismatch'), true);
                return;
            }
            if (!u || !p) {
                this.showToast(Locales.t('fillCredentials'), true);
                return;
            }
            try {
                await API.signUp(u, p, document.getElementById('auth-invite').value, document.getElementById('auth-nick').value);
                this.showHall();
            } catch (err) {
                this.showToast(err.message, true);
            }
        });

        document.getElementById('form-admin')?.addEventListener('submit', async (e) => {
            e.preventDefault();
            const login = document.getElementById('admin-login').value;
            const pass = document.getElementById('admin-password').value;
            try {
                await API.adminLogin(login, pass);
                this.showHall();
            } catch (err) {
                this.showToast(err.message, true);
            }
        });

        document.getElementById('btn-guest-login')?.addEventListener('click', async () => {
            const u = document.getElementById('auth-username')?.value;
            try {
                await API.guestLogin(u);
                this.showHall();
            } catch (err) {
                this.showToast(err.message, true);
            }
        });

        // Hall screen events
        document.getElementById('btn-refresh-hall')?.addEventListener('click', () => this.refreshHallRooms());
        document.getElementById('btn-open-create-room')?.addEventListener('click', () => this.openModal('createRoom'));

        // Create room form
        document.getElementById('form-create-room')?.addEventListener('submit', async (e) => {
            e.preventDefault();
            const title = document.getElementById('create-room-title').value;
            const desc = document.getElementById('create-room-desc').value;
            const seats = document.getElementById('create-room-seats').value;
            try {
                const room = await API.createRoom(title, desc, seats);
                this.closeModal();
                this.showRoom(room.id);
            } catch (err) {
                this.showToast(err.message, true);
            }
        });

        // Room screen events
        document.getElementById('btn-toggle-ready')?.addEventListener('click', async () => {
            try {
                if (API.hubConnection && API.hubConnection.state === 'Connected') {
                    await API.hubConnection.invoke('ToggleParanoiaReady', this.state.roomId);
                } else {
                    // Re-fetch
                    await this.refreshRoom();
                }
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        document.getElementById('btn-clear-roles')?.addEventListener('click', async () => {
            try {
                await API.clearRolePool(this.state.roomId);
                await this.refreshRoom();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        document.querySelectorAll('.btn-role-plus').forEach(btn => {
            btn.addEventListener('click', async () => {
                const role = btn.dataset.role;
                const current = this.state.roomData?.rolesPool[role] || 0;
                try {
                    await API.updateRolePool(this.state.roomId, role, current + 1);
                    await this.refreshRoom();
                } catch (e) {
                    this.showToast(e.message, true);
                }
            });
        });

        document.querySelectorAll('.btn-role-minus').forEach(btn => {
            btn.addEventListener('click', async () => {
                const role = btn.dataset.role;
                const current = this.state.roomData?.rolesPool[role] || 0;
                if (current <= 0) return;
                try {
                    await API.updateRolePool(this.state.roomId, role, current - 1);
                    await this.refreshRoom();
                } catch (e) {
                    this.showToast(e.message, true);
                }
            });
        });

        document.getElementById('btn-convene-game')?.addEventListener('click', async () => {
            try {
                await API.startParanoiaGame(this.state.roomId);
                this.showGame(this.state.roomId);
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        // Game screen: Intro Ready
        document.getElementById('btn-intro-ready')?.addEventListener('click', async () => {
            try {
                await API.submitAction(this.state.roomId, 'intro_ready');
                await this.refreshGameState();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        // Game screen: Overtime target picker(tap a player; tap again to unselect)
        document.querySelectorAll('.target-chip').forEach(chip => {
            chip.addEventListener('click', () => {
                const group = parseInt(chip.dataset.group, 10);
                const id = parseInt(chip.dataset.id, 10);
                const sel = this.state.sel || [null, null];
                sel[group] = sel[group] === id ? null : id;
                this.state.sel = sel;
                this.state.selectedOvertimeTargets = sel.filter(Boolean);
                document.querySelectorAll(`.target-chip[data-group="${group}"]`).forEach(c => {
                    c.classList.toggle('is-selected', sel[group] !== null && parseInt(c.dataset.id, 10) === sel[group]);
                });
                const revText = document.getElementById('review-selection-text');
                if (revText) revText.innerHTML = this.selectionSummary();
            });
        });

        document.querySelectorAll('.role-inspect-btn').forEach(el => {
            el.addEventListener('click', () => this.openModal('roleDirectory'));
        });

        document.getElementById('btn-submit-action')?.addEventListener('click', async () => {
            try {
                const action = this.state.gameState?.overtimeAction;
                const sel = this.state.sel || [null, null];
                if (action?.eligibleTargets1?.length && !sel[0]) { this.showToast(Locales.t('chooseColleague'), true); return; }
                if (action?.target2Label && !sel[1]) { this.showToast(Locales.t('chooseSecond'), true); return; }
                const targets = this.state.selectedOvertimeTargets;
                await API.submitAction(this.state.roomId, 'overtime_action', targets);
                this.showToast(Locales.t('actionSubmitted'));
                await this.refreshGameState();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        document.getElementById('btn-overtime-skip')?.addEventListener('click', async () => {
            try {
                await API.submitAction(this.state.roomId, 'overtime_skip');
                this.state.selectedOvertimeTargets = [];
                this.state.sel = [null, null];
                this.showToast(Locales.t('actionSkipped'));
                await this.refreshGameState();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        document.getElementById('btn-overtime-ready')?.addEventListener('click', async () => {
            try {
                await API.submitAction(this.state.roomId, 'overtime_ready');
                await this.refreshGameState();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        // Game screen: Morning Convene Board
        document.getElementById('btn-convene-board')?.addEventListener('click', async () => {
            try {
                await API.submitAction(this.state.roomId, 'director_start_board');
                await this.refreshGameState();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        // Game screen: Board Meeting Controls
        document.getElementById('select-director-candidate')?.addEventListener('change', async (e) => {
            const val = e.target.value ? parseInt(e.target.value, 10) : null;
            this.state.directorSelectedCandidate = val;
            if (val) {
                try {
                    await API.submitAction(this.state.roomId, 'director_select', [], val);
                    await this.refreshGameState();
                } catch (err) {
                    this.showToast(err.message, true);
                    await this.refreshGameState(); // drop the rejected choice from the UI
                }
            }
        });

        document.getElementById('btn-director-fire')?.addEventListener('click', () => {
            if (!this.state.directorSelectedCandidate) {
                this.showToast(Locales.t('selectCandidatePrompt'), true);
                return;
            }
            this.openModal('confirmFire');
        });

        document.getElementById('btn-confirm-fire-final')?.addEventListener('click', async () => {
            try {
                const candidateId = this.state.directorSelectedCandidate;
                await API.submitAction(this.state.roomId, 'director_fire', [], candidateId);
                this.closeModal();
                await this.refreshGameState();
            } catch (e) {
                this.closeModal();
                this.showToast(e.message, true);
                await this.refreshGameState();
            }
        });

        document.getElementById('btn-director-veto')?.addEventListener('click', () => {
            this.openModal('confirmVeto');
        });

        document.getElementById('btn-confirm-veto-final')?.addEventListener('click', async () => {
            try {
                await API.submitAction(this.state.roomId, 'director_veto');
                this.closeModal();
                await this.refreshGameState();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        document.getElementById('btn-director-skip')?.addEventListener('click', async () => {
            try {
                await API.submitAction(this.state.roomId, 'director_skip');
                await this.refreshGameState();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        // Game screen: Evening Finish
        document.getElementById('btn-evening-finish')?.addEventListener('click', async () => {
            try {
                await API.submitAction(this.state.roomId, 'evening_finish');
                await this.refreshGameState();
            } catch (e) {
                this.showToast(e.message, true);
            }
        });

        // Room: leave room(host: close it for everyone, with confirmation)
        document.getElementById('btn-leave-room')?.addEventListener('click', async () => {
            const room = this.state.roomData;
            if (room && room.host.id === API.user?.id) {
                this.openModal('confirmCloseRoom');
                return;
            }
            try {
                await API.leaveParanoiaRoom(this.state.roomId);
            } catch (e) {
                this.showToast(e.message, true);
                return;
            }
            this.state.roomData = null;
            this.showHall();
        });

        // Host only: close the room / end the game early
        document.getElementById('btn-end-game-early')?.addEventListener('click', () => this.openModal('confirmEndGame'));
        const hostCloseHandler = async () => {
            const roomId = this.state.roomId;
            try {
                await API.closeParanoiaRoom(roomId);
                try { await API.leaveParanoiaRoom(roomId); } catch (_) { /* room already closed */ }
                this.state.activeModal = null;
                this.state.gameState = null;
                this.state.roomData = null;
                this.showHall();
            } catch (e) {
                this.showToast(e.message, true);
            }
        };
        document.getElementById('btn-confirm-close-room')?.addEventListener('click', hostCloseHandler);
        document.getElementById('btn-confirm-end-game')?.addEventListener('click', hostCloseHandler);

        // Game screen: End Game Return
        document.getElementById('btn-end-game-hall')?.addEventListener('click', async () => {
            try {
                await API.endParanoiaSession(this.state.roomId);
            } catch (e) {
                this.showToast(e.message, true);
            }
            this.showHall();
        });

        // Comms: Chat tab switching
        document.querySelectorAll('.comms-tab').forEach(tab => {
            tab.addEventListener('click', async () => {
                const scope = tab.dataset.scope;
                this.state.activeChatScope = scope;
                document.querySelectorAll('.comms-tab').forEach(t => t.classList.toggle('active', t.dataset.scope === scope));
                this.render();
                await this.refreshChat(scope);
            });
        });

        // Comms: Chat send
        document.getElementById('form-chat')?.addEventListener('submit', async (e) => {
            e.preventDefault();
            const input = document.getElementById('chat-input');
            const text = input?.value?.trim();
            if (!text) return;
            try {
                await API.sendChat(this.state.roomId, this.state.activeChatScope, text);
                input.value = '';
                await this.refreshChat(this.state.activeChatScope);
            } catch (err) {
                this.showToast(err.message, true);
            }
        });
    }
};

// Bootstrap application on load
window.addEventListener('DOMContentLoaded', () => {
    App.init();
});