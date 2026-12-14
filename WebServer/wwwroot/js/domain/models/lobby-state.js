export const projectLobbyState = (users = [], settings = {}, hostId = null) => ({
    participants: users.map(user => ({
        id: Number(user.id),
        name: user.nickname ?? user.username ?? '',
        avatarUrl: user.avatarUrl ?? null,
        isReady: Boolean(user.isReady),
        isConnected: Boolean(user.isConnected ?? user.IsConnected ?? true),
        isHost: Number(user.id) === Number(hostId) || Boolean(user.isHost)
    })),
    settings: {
        rolePool: settings.rolePool ?? { }
    }
});