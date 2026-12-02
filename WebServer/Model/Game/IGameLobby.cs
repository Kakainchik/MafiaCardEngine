using WebServer.Shared.Common;

namespace WebServer.Model.Game
{
    public interface IGameLobby<TSettings, TValidation>
    {
        int RoomId { get; }
        long HostId { get; }
        GameStatus Status { get; set; }
        TSettings Settings { get; }

        bool TryUpdateSettings(Func<TSettings, TSettings> updater);
        TValidation Validate(int playersCount);
    }
}