using System.Collections.Concurrent;
using WebServer.Model.ParanoiaCorp;
using WebServer.Shared;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Model.Game
{
    public class ParanoiaSessionRepository :
        IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation>
    {
        private readonly ConcurrentDictionary<int, ParanoiaLobby> lobbies = new();
        private readonly ConcurrentDictionary<int, ParanoiaSession> sessions = new();

        public GameSignature Game => GameSignature.PARANOIA_CORP;

        public ParanoiaSessionRepository()
        {
            
        }

        public void CreateLobby(int roomId, long hostId)
        {
            IDictionary<RoleSignature, int> rolePool = new Dictionary<RoleSignature, int>()
            {
                [RoleSignature.GENERAL_DIRECTOR] = 1
            };
            LobbySettings defaultSettings = new LobbySettings(rolePool);
            ParanoiaLobby newLobby = new ParanoiaLobby(roomId, hostId, defaultSettings);
            lobbies.TryAdd(roomId, newLobby);
        }

        public ParanoiaLobby? GetLobby(int roomId)
        {
            return lobbies.TryGetValue(roomId, out var lobby) ? lobby : null;
        }

        public void RemoveLobby(int sessionId)
        {
            lobbies.TryRemove(sessionId, out _);
            sessions.TryRemove(sessionId, out _);
        }

        public bool TryUpdateSettings(int roomId,
            Func<LobbySettings, LobbySettings> updater,
            out LobbySettings? updatedSettings)
        {
            updatedSettings = null;

            if(!lobbies.TryGetValue(roomId, out ParanoiaLobby? lobby))
                return false;

            if(!lobby.TryUpdateSettings(updater))
                return false;

            updatedSettings = lobby.Settings;
            return true;
        }

        public ParanoiaSession? GetSession(int sessionId)
        {
            return sessions.TryGetValue(sessionId, out var lobby) ? lobby : null;
        }

        public bool TryCreateSession(ParanoiaSession session)
        {
            if(!sessions.TryAdd(session.SessionId, session))
                return false;

            if(!lobbies.TryGetValue(session.SessionId, out var lobby))
            {
                sessions.TryRemove(session.SessionId, out _);
                return false;
            }

            lobby.Status = GameStatus.IN_PROGRESS;

            session.GameEnded += Session_GameEnded;
            return true;
        }

        private void Session_GameEnded(object? sender, EventArgs e)
        {
            ParanoiaSession? session = sender as ParanoiaSession;
            if(session is null)
                return;

            session.GameEnded -= Session_GameEnded;
            RemoveLobby(session.SessionId);
        }
    }
}