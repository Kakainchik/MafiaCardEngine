// Paranoia Corp - API Client & SignalR Real-Time Manager

function readTokenIdentity(token) {
    try {
        const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
        return { id: payload.sub || payload.nameid || payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'], username: payload.name || payload.unique_name || '' };
    } catch (_) { return null; }
}

const API = {
    token: localStorage.getItem('jwt') || null,
    user: readTokenIdentity(localStorage.getItem('jwt') || '') || null,
    roomConnection: null,
    paranoiaConnection: null,
    activeRoomId: null,
    avatarV: Date.now(),

    setAuth(authResponse, isAdmin = false) {
        this.token = authResponse.jwtToken;
        this.user = {
            id: authResponse.id ?? readTokenIdentity(this.token)?.id,
            username: authResponse.username ?? readTokenIdentity(this.token)?.username ?? '',
            isAdmin: isAdmin || this.tokenHasRole(authResponse.jwtToken, 'Admin')
        };
        localStorage.setItem('jwt', this.token);
    },

    tokenHasRole(token, expectedRole) {
        try {
            const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
            return Object.entries(payload).some(([key, value]) =>
                (key === 'role' || key.endsWith('/role')) &&
                (Array.isArray(value) ? value : [value]).includes(expectedRole));
        } catch (_) {
            return false;
        }
    },

    clearAuth() {
        this.token = null;
        this.user = null;
        localStorage.removeItem('jwt');
        localStorage.removeItem('user');
        this.disconnect();
    },

    isAdmin() { return !!this.user?.isAdmin || this.tokenHasRole(this.token, 'Admin'); },
    isAuthenticated() { return !!this.token; },

    async request(path, options = {}, retryAfterRefresh = true) {
        const headers = { ...(options.headers || {}), 'Accept-Language': Locales.culture };
        if (options.body != null && typeof options.body === 'string') {
            headers['Content-Type'] = 'application/json';
        }
        if (this.token) headers.Authorization = `Bearer ${this.token}`;

        const res = await fetch(path, { ...options, headers, credentials: 'same-origin' });
        const raw = await res.text();
        let data = null;
        if (raw) {
            try { data = JSON.parse(raw); } catch (_) { data = raw; }
        }

        if (res.status === 401) {
            if (retryAfterRefresh && !path.includes('/api/auth/refresh-token')) {
                try {
                    const refresh = await fetch('/api/auth/refresh-token', {
                        method: 'POST',
                        headers: { 'Accept-Language': Locales.culture },
                        credentials: 'same-origin'
                    });
                    if (refresh.ok) {
                        const authResponse = await refresh.json();
                        this.setAuth(authResponse, !!this.user?.isAdmin);
                        return this.request(path, options, false);
                    }
                } catch (_) { }
            }
            this.clearAuth();
            window.dispatchEvent(new CustomEvent('auth-expired'));
            throw new Error(typeof data === 'string' && data ? data : Locales.t('sessionExpired'));
        }
        if (!res.ok) {
            const validationErrors = data?.errors && typeof data.errors === 'object'
                ? Object.values(data.errors).flat().filter(Boolean).join('\n')
                : '';
            const message = typeof data === 'string' ? data
                : data?.error || data?.message || validationErrors || data?.title ||
                (Array.isArray(data) ? data.join('\n') : null) ||
                Locales.t('requestFailed').replace('{status}', res.status);
            throw Object.assign(new Error(message), { status: res.status });
        }
        return data;
    },

    async signIn(username, password) {
        const res = await this.request('/api/auth/sign-in', { method: 'POST', body: JSON.stringify({ username, password }) });
        this.setAuth(res);
        return res;
    },
    async signUp(username, password, inviteCode, nickname) {
        const request = { username, password, inviteCode };
        if (nickname?.trim()) request.nickname = nickname.trim();
        await this.request('/api/auth/sign-up', { method: 'POST', body: JSON.stringify(request) });
        return this.signIn(username, password);
    },
    async adminLogin(username, password) {
        const res = await this.request('/api/auth/admin-sign-in', { method: 'POST', body: JSON.stringify({ username, password }) });
        this.setAuth(res, true);
        return res;
    },
    async signOut() {
        try { await this.request('/api/auth/revoke-token', { method: 'POST' }); } catch (_) { }
        this.clearAuth();
    },
    async guestLogin(username) {
        const res = await this.request('/api/auth/guest-sign-in', { method: 'POST', body: JSON.stringify({ username }) });
        this.setAuth(res);
        return res;
    },

    avatarUrl(id) { return `/api/profile/avatar/${id}?v=${this.avatarV}`; },
    async uploadAvatar(blob) {
        await this.request('/api/profile/avatar', { method: 'PUT', headers: { 'Content-Type': blob.type || 'application/octet-stream' }, body: blob });
        this.avatarV = Date.now();
    },
    async deleteAvatar() {
        await this.request('/api/profile/avatar', { method: 'DELETE' });
        this.avatarV = Date.now();
    },
    async getProfile() { return this.request('/api/profile/me'); },
    async changeNickname(nickname) {
        await this.request('/api/profile/nickname', { method: 'POST', body: JSON.stringify({ nickname }) });
    },

    async getRooms(page = 1) {
        return this.request(`/api/hall/${page}?onlyValid=true`);
    },

    async getHallRoom(roomId) {
        return this.request(`/api/hall/room?id=${encodeURIComponent(roomId)}`);
    },

    async createRoom(title, description, maxSeats = 6) {
        return this.request('/api/hall/room', {
            method: 'POST',
            body: JSON.stringify({
                title,
                description,
                maxSeats: parseInt(maxSeats, 10),
                game: window.GameSignature.PARANOIA_CORP
            })
        });
    },

    async getRoleDirectory() {
        return this.request('/api/paranoia/roles');
    },

    async getRoleMetadata(role) {
        const roleSignature = typeof role === 'string' ? window.RoleSignature[role] : Number(role);
        return this.request(`/api/paranoia/role-metadata?role=${encodeURIComponent(roleSignature)}`);
    },

    async getLobbySettings(roomId) {
        return this.request(`/api/paranoia/room/${roomId}`);
    },

    async startParanoiaGame(roomId) {
        return this.request(`/api/paranoia/room/${roomId}/start`, { method: 'POST' });
    },

    async getGameState(roomId) {
        const result = await this.request(`/api/paranoia/room/${roomId}/game-state`);
        return result?.value ?? result;
    },

    async getPlayerSelfState(roomId) {
        const result = await this.request(`/api/paranoia/room/${roomId}/self-state`);
        return result?.value ?? result;
    },

    async closeParanoiaRoom(roomId) {
        return this.request(`/api/paranoia/room/${roomId}/close`, { method: 'POST' });
    },

    async submitAction(roomId, actionType, targetIds = [], targetId = null, selectedAbility = null) {
        const action = typeof actionType === 'string' ? window.SubmitPlayerAction[actionType] : actionType;
        const body = { actionType: action };
        if (action === window.SubmitPlayerAction.OVERTIME_ACTION) body.targetIds = targetIds;
        if (action === window.SubmitPlayerAction.OVERTIME_PARAMETERIZED_ACTION) {
            body.targetIds = targetIds;
            body.selectedAbility = selectedAbility;
        }
        if (action === window.SubmitPlayerAction.DIRECTOR_SELECT_CANDIDATE) body.targetId = targetId;
        return this.request(`/api/paranoia/room/${roomId}/action`, { method: 'POST', body: JSON.stringify(body) });
    },
    async sendChat(roomId, scope, message) {
        const chatScope = typeof scope === 'string' ? window.ChatScope[scope] : scope;
        return this.request(`/api/paranoia/room/${roomId}/chat`, { method: 'POST', body: JSON.stringify({ scope: chatScope, message }) });
    },

    async connectSignalR(roomId) {
        if (!this.token) return null;
        this.activeRoomId = roomId;
        if (typeof signalR === 'undefined') {
            throw new Error(Locales.t('hubUnavailable'));
        }

        try {
            if (!this.roomConnection || this.roomConnection.state === 'Disconnected') {
                this.roomConnection = new signalR.HubConnectionBuilder()
                    .withUrl(`/hub/room?accessToken=${encodeURIComponent(this.token)}`)
                    .withAutomaticReconnect([0, 2000, 5000, 10000])
                    .configureLogging(signalR.LogLevel.Warning)
                    .build();
                this.bindRoomEvents(this.roomConnection);
                await this.roomConnection.start();
                const joined = await this.roomConnection.invoke('JoinRoom', roomId);
                this.dispatch('room-joined', joined);
            }
            if (!this.paranoiaConnection || this.paranoiaConnection.state === 'Disconnected') {
                this.paranoiaConnection = new signalR.HubConnectionBuilder()
                    .withUrl(`/hub/paranoia?accessToken=${encodeURIComponent(this.token)}`)
                    .withAutomaticReconnect([0, 2000, 5000, 10000])
                    .configureLogging(signalR.LogLevel.Warning)
                    .build();
                this.bindParanoiaEvents(this.paranoiaConnection);
                await this.paranoiaConnection.start();
            }
            return true;
        } catch (err) {
            throw err;
        }
    },

    bindRoomEvents(connection) {
        connection.on('RoomPlayerConnected', player => this.dispatch('room-player-connected', player));
        connection.on('RoomPlayerDisconnected', id => this.dispatch('room-player-disconnected', { id }));
        connection.on('RoomReadyUpdated', (id, isReady) => this.dispatch('room-ready-updated', { id, isReady }));
        connection.on('RoomClosed', roomId => this.dispatch('room-closed', { roomId }));
    },

    bindParanoiaEvents(connection) {
        connection.on('ParanoiaSettingsUpdated', settings => this.dispatch('settings-updated', settings));
        connection.on('ParanoiaGameStarted', state => this.dispatch('game-started', state));
        connection.on('ParanoiaStageChanged', () => this.dispatch('game-updated'));
        connection.on('ParanoiaReadinessChanged', state => this.dispatch('readiness-updated', state));
        connection.on('ParanoiaBoardDataReceived', state => this.dispatch('board-updated', state));
        connection.on('ParanoiaCandidateChanged', id => this.dispatch('candidate-updated', { id }));
        connection.on('ParanoiaCandidateElected', id => this.dispatch('candidate-elected', { id }));
        connection.on('ParanoiaVetoUsed', () => this.dispatch('game-updated'));
        connection.on('ParanoiaChatReceived', (senderName, scope, message) => this.dispatch('chat-received', { senderName, scope, message, timestamp: new Date().toLocaleTimeString() }));
        connection.on('PublicNewsReceived', news => this.dispatch('public-news', { news }));
        connection.on('PrivateMemosReceived', memos => this.dispatch('private-memos', { memos }));
        connection.on('ParanoiaGameEnded', result => this.dispatch('game-ended', result));
    },

    dispatch(name, detail = {}) { window.dispatchEvent(new CustomEvent(`paranoia-${name}`, { detail })); },

    async updateRole(roomId, role, count) {
        if (!this.paranoiaConnection || this.paranoiaConnection.state !== 'Connected') throw new Error(Locales.t('hubUnavailable'));
        const roleSignature = typeof role === 'string' ? window.RoleSignature[role] : role;
        return this.paranoiaConnection.invoke('UpdateRole', roomId, roleSignature, count);
    },
    async clearRoles(roomId) {
        if (!this.paranoiaConnection || this.paranoiaConnection.state !== 'Connected') throw new Error(Locales.t('hubUnavailable'));
        return this.paranoiaConnection.invoke('ClearRoles', roomId);
    },
    async toggleReady(roomId) {
        if (!this.roomConnection || this.roomConnection.state !== 'Connected') throw new Error(Locales.t('hubUnavailable'));
        return this.roomConnection.invoke('ToggleReady', roomId);
    },

    async disconnect() {
        const connections = [this.paranoiaConnection, this.roomConnection];
        this.paranoiaConnection = this.roomConnection = null;
        this.activeRoomId = null;
        await Promise.all(connections.filter(Boolean).map(connection => connection.stop().catch(() => {})));
    }
};

window.API = API;