using GameLogic;
using GameLogic.ParanoiaCorp;
using GameLogic.Roles;
using Microsoft.AspNetCore.SignalR;
using WebServer.Hubs;
using WebServer.Model.Game;
using WebServer.Model.ParanoiaCorp;
using WebServer.Model.Room;
using WebServer.Model.User;
using WebServer.Resources;
using WebServer.Shared.Extensions;
using WebServer.Shared.GameObjects;
using WebServer.Shared.HubObjects;
using WebServer.Shared.ParanoiaCorp.Extensions;
using ParanoiaRoleSignature = WebServer.Shared.ParanoiaCorp.GameObjects.RoleSignature;

namespace WebServer.Services
{
    public interface IParanoiaLobbyService
    {
        ParanoiaRoomDTO GetLobby(int roomId);
        Task SetRoleAsync(int roomId, ulong userId, ParanoiaRoleSignature role, int count);
        Task ClearRolesAsync(int roomId, ulong userId);
       (bool IsValid, List<string> Errors) ValidateLobby(int roomId);
        Task<ParanoiaGameSession> StartGameAsync(int roomId, ulong hostId);
        void EndSession(int roomId, ulong userId);
        Task CloseRoomAsync(int roomId, ulong userId);
    }

    public class ParanoiaLobbyService : IParanoiaLobbyService
    {
        private readonly IWaitRoomRepository roomRepository;
        private readonly IParanoiaGameRepository gameRepository;
        private readonly IHubContext<LobbyHub> hubContext;
        private readonly GameStatsRecorder? stats;

        public ParanoiaLobbyService(IWaitRoomRepository roomRepository,
            IParanoiaGameRepository gameRepository,
            IHubContext<LobbyHub> hubContext,
            GameStatsRecorder? stats = null)
        {
            this.stats = stats;
            this.roomRepository = roomRepository;
            this.gameRepository = gameRepository;
            this.hubContext = hubContext;
        }

        public ParanoiaRoomDTO GetLobby(int roomId)
        {
            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            if(room == null)
            {
                throw new KeyNotFoundException(ParanoiaMessages.GetCurrent("RoomNotFound", roomId));
            }

            (bool IsValid, List<string> Errors) validation = ValidateLobby(roomId);
            Dictionary<string, int> rolesPool = roomRepository.GetParanoiaRoles(roomId)
                .ToDictionary(kvp => kvp.Key.ToString(), kvp => kvp.Value);

            List<ParanoiaRoomPlayerDTO> players = room.Players.Values.Select(p => new ParanoiaRoomPlayerDTO
            {
                Id = p.Id,
                Username = p.Username,
                IsReady = p.IsReady,
                IsHost = p.Id == room.Host.Id
            }).ToList();

            return new ParanoiaRoomDTO
            {
                Id = room.Id,
                Title = room.Title,
                Description = room.Description,
                Host = new UserDTO(room.Host.Id, room.Host.Username),
                Players = players,
                MaxSeats = room.MaxSeats,
                RolesPool = rolesPool,
                TotalRolesCount = rolesPool.Values.Sum(),
                IsValid = validation.IsValid,
                ValidationErrors = validation.Errors,
                IsGameStarted = gameRepository.HasGame(roomId)
            };
        }

        public async Task SetRoleAsync(int roomId, ulong userId, ParanoiaRoleSignature role, int count)
        {
            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            if(room == null || room.Host.Id != userId)
            {
                throw new UnauthorizedAccessException(ParanoiaMessages.GetCurrent("HostConfigureRolesOnly"));
            }
            roomRepository.SetParanoiaRole(roomId, role, count);
            await BroadcastLobbyUpdateAsync(roomId);
        }

        public async Task ClearRolesAsync(int roomId, ulong userId)
        {
            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            if(room == null || room.Host.Id != userId)
            {
                throw new UnauthorizedAccessException(ParanoiaMessages.GetCurrent("HostConfigureRolesOnly"));
            }
            roomRepository.ClearParanoiaRoles(roomId);
            await BroadcastLobbyUpdateAsync(roomId);
        }

        private async Task BroadcastLobbyUpdateAsync(int roomId)
        {
            await hubContext.Clients.Group(LobbyHubConstants.MapGroupName(roomId))
                .SendAsync("ParanoiaRoomUpdated", roomId);
        }

        public void EndSession(int roomId, ulong userId)
        {
            var game = gameRepository.GetGame(roomId);
            if(game == null)
            {
                roomRepository.DeleteRoom(roomId);
                return;
            }

            if(!game.Players.Any(p => p.Id == userId))
            {
                throw new UnauthorizedAccessException(ParanoiaMessages.GetCurrent("ParticipantCloseSessionOnly"));
            }

            roomRepository.DeleteRoom(roomId);
            gameRepository.RemoveGame(roomId);
        }

        /// <summary>
        /// Host-only: closes the room. If a game is running it is terminated early
        ///(no results are recorded). All connected members are notified.
        /// </summary>
        public async Task CloseRoomAsync(int roomId, ulong userId)
        {
            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            if(room == null)
            {
                throw new KeyNotFoundException(ParanoiaMessages.GetCurrent("RoomNotFound", roomId));
            }

            if(room.Host.Id != userId)
            {
                throw new UnauthorizedAccessException(ParanoiaMessages.GetCurrent("HostCloseRoomOnly"));
            }

            gameRepository.RemoveGame(roomId);
            roomRepository.DeleteRoom(roomId);

            await hubContext.Clients.Group(LobbyHubConstants.MapGroupName(roomId))
                .SendAsync("ParanoiaRoomClosed", roomId);
        }

        public(bool IsValid, List<string> Errors) ValidateLobby(int roomId)
        {
            List<string> errors = new List<string>();
            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            if(room == null)
            {
                errors.Add(ParanoiaMessages.GetCurrent("RoomDoesNotExist"));
                return(false, errors);
            }

            int playersCount = room.Players.Count;
            if(playersCount < GameEngine.MIN_PLAYERS)
            {
                errors.Add(ParanoiaMessages.GetCurrent("MinimumEmployeesRequired", GameEngine.MIN_PLAYERS));
            }

            IReadOnlyDictionary<ParanoiaRoleSignature, int> rolesPool = roomRepository.GetParanoiaRoles(roomId);
            int totalRoles = rolesPool.Values.Sum();

            if(totalRoles != playersCount)
            {
                errors.Add(ParanoiaMessages.GetCurrent("HeadcountMismatch", totalRoles, playersCount));
            }

            if(!rolesPool.TryGetValue(ParanoiaRoleSignature.GENERAL_DIRECTOR, out int gdCount) || gdCount != 1)
            {
                errors.Add(ParanoiaMessages.GetCurrent("OneDirectorRequired"));
            }

            int distinctFactions = rolesPool.Keys
                .Select(r => r.GetTeam())
                .Distinct()
                .Count();

            if(distinctFactions < 2)
            {
                errors.Add(ParanoiaMessages.GetCurrent("TwoFactionsRequired"));
            }

            return(errors.Count == 0, errors);
        }

        public async Task<ParanoiaGameSession> StartGameAsync(int roomId, ulong hostId)
        {
            WaitRoomDomain? room = roomRepository.GetRoom(roomId);
            if(room == null)
            {
                throw new KeyNotFoundException(ParanoiaMessages.GetCurrent("RoomNotFound", roomId));
            }

            if(room.Host.Id != hostId)
            {
                throw new UnauthorizedAccessException(ParanoiaMessages.GetCurrent("HostStartGameOnly"));
            }

            (bool IsValid, List<string> Errors) validation = ValidateLobby(roomId);
            if(!validation.IsValid)
            {
                throw new InvalidOperationException(ParanoiaMessages.GetCurrent("CannotStartGame", string.Join("; ", validation.Errors)));
            }

            IReadOnlyDictionary<ParanoiaRoleSignature, int> rolesPool = roomRepository.GetParanoiaRoles(roomId);
            List<ParanoiaRoleSignature> unorderedRoles = new List<ParanoiaRoleSignature>();
            foreach(KeyValuePair<ParanoiaRoleSignature, int> kvp in rolesPool)
            {
                for(int i = 0; i < kvp.Value; i++)
                {
                    unorderedRoles.Add(kvp.Key);
                }
            }

            ParanoiaRoleSignature[] shuffledRoles = unorderedRoles.ToArray();
            Random.Shared.Shuffle(shuffledRoles);

            ulong[] playerIds = room.Players.Keys.ToArray();
            PlayerDomain[] domains = new PlayerDomain[playerIds.Length];
            RGB[] colors = ColorBank.GetRandomColors(playerIds.Length);

            for(int i = 0; i < playerIds.Length; i++)
            {
                Role role = shuffledRoles[i].MakeGameRole();
                Player logicPlayer = new Player(playerIds[i], role);
                string username = room.Players[playerIds[i]].Username;
                domains[i] = new PlayerDomain(username, colors[i], logicPlayer);
            }

            ParanoiaGameSession session = new ParanoiaGameSession(roomId, domains, hubContext, roomRepository, stats);
            gameRepository.AddGame(roomId, session);

            // Notify all players in lobby that game has started
            string groupName = LobbyHubConstants.MapGroupName(roomId);
            await hubContext.Clients.Group(groupName).SendAsync("ParanoiaGameStarted", roomId);

            return session;
        }
    }
}