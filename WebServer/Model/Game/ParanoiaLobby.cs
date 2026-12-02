using GameLogic.ParanoiaCorp;
using WebServer.Shared.Common;
using WebServer.Shared.ParanoiaCorp.Extensions;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Model.Game
{
    public class ParanoiaLobby : IGameLobby<LobbySettings, SettingsValidation>
    {
        public int RoomId { get; }
        public long HostId { get; }
        public GameStatus Status { get; set; }
        public LobbySettings Settings { get; private set; }

        public ParanoiaLobby(int roomId, long hostId, LobbySettings settings)
        {
            RoomId = roomId;
            HostId = hostId;
            Settings = settings;

            Status = GameStatus.LOBBY_SETUP;
        }

        public bool TryUpdateSettings(Func<LobbySettings, LobbySettings> updater)
        {
            if(Status == GameStatus.LOBBY_SETUP)
            {
                Settings = updater(Settings);
                return true;
            }
            else return false;
        }

        public SettingsValidation Validate(int playersCount)
        {
            bool minEmployees = true;
            if(playersCount < GameEngine.MIN_PLAYERS)
            {
                minEmployees = false;
            }

            bool headcountMatch = true;
            IReadOnlyDictionary<RoleSignature, int> rolesPool = Settings.RolePool.AsReadOnly();
            int totalRoles = rolesPool.Values.Sum();
            if(totalRoles != playersCount)
            {
                headcountMatch = false;
            }

            bool generalDirector = true;
            if(!rolesPool.TryGetValue(RoleSignature.GENERAL_DIRECTOR, out int gdCount) || gdCount != 1)
            {
                generalDirector = false;
            }

            bool minFactions = true;
            int distinctFactions = rolesPool.Keys
                .Select(r => r.GetTeam())
                .Distinct()
                .Count();
            if(distinctFactions < 2)
            {
                minFactions = false;
            }

            return new SettingsValidation
            {
                MinEmployeesValid = minEmployees,
                GeneralDirectorValid = generalDirector,
                HeadcountMatch = headcountMatch,
                MinFactionsValid = minFactions
            };
        }
    }
}