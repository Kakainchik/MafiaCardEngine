using WebServer.Shared.Common;

namespace WebServer.Model.Game
{
    public interface IGameSessionRepository
    {
        GameSignature Game { get; }
        void CreateLobby(int roomId, long hostId);
        void RemoveLobby(int roomId);
    }

    public interface IGameSessionRepository<TLobby, TSession, TSettings, TValidation> : IGameSessionRepository
        where TLobby : class, IGameLobby<TSettings, TValidation>
    {
        TLobby? GetLobby(int roomId);
        TSession? GetSession(int sessionId);
        bool TryUpdateSettings(int sessionId, Func<TSettings, TSettings> updater, out TSettings? updatedSettings);
        bool TryCreateSession(TSession session);
    }
}