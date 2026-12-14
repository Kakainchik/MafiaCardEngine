using GameLogic;
using GameLogic.ParanoiaCorp;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Extensions;
using GameLogic.ParanoiaCorp.Roles;
using Microsoft.AspNetCore.SignalR;
using WebServer.Dispatchers;
using WebServer.Helpers;
using WebServer.Hubs;
using WebServer.Model.Game;
using WebServer.Model.ParanoiaCorp;
using WebServer.Model.Room;
using WebServer.Resources;
using WebServer.Shared.Model;
using WebServer.Shared.ParanoiaCorp.Contracts;
using WebServer.Shared.ParanoiaCorp.Extensions;
using WebServer.Shared.ParanoiaCorp.Model;
using WebServer.Shared.ParanoiaCorp.Resources;

namespace WebServer.Services.ParanoiaCorp
{
    public interface IParanoiaService
    {
        Result<long> GetHostId(int sessionId);
        Result<LobbySettings> GetLobbySettings(int sessionId);
        Result<LobbySettings> SetRole(int sessionId, RoleSignature role, int count);
        Result<LobbySettings> ClearRoles(int sessionId);
        Task<Result<AggregateValidationDTO>> StartSessionAsync(int sessionId);
        Result<GameStateDTO> GetGameState(int sessionId);
        Result<PlayerSelfStateDTO> GetPlayerSelfState(long userId, int sessionId);
        Task<Result> SubmitActionAsync(PlayerActionRequest req);
        Task SubmitIntroReadyAsync(long userId, int sessionId);
        Task<Result> SendChatMessageAsync(long userId, int sessionId, ChatScope scope, string message);
    }

    public class ParanoiaService : IParanoiaService
    {
        private readonly IRoomService roomService;
        private readonly IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation> sessionRepository;
        private readonly IPlayerActionDispatcher playerActionDispatcher;
        private readonly IHubContext<ParanoiaHub> hubContext;

        public ParanoiaService(IRoomService roomService,
            IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation> sessionRepository,
            IPlayerActionDispatcher playerActionDispatcher,
            IHubContext<ParanoiaHub> hubContext)
        {
            this.roomService = roomService;
            this.sessionRepository = sessionRepository;
            this.playerActionDispatcher = playerActionDispatcher;
            this.hubContext = hubContext;
        }

        public Result<long> GetHostId(int sessionId)
        {
            ParanoiaLobby? lobby = sessionRepository.GetLobby(sessionId);
            if(lobby is null)
            {
                return Errors.RoomNotFound(sessionId);
            }

            return lobby.HostId;
        }

        public Result<LobbySettings> GetLobbySettings(int sessionId)
        {
            ParanoiaLobby? lobby = sessionRepository.GetLobby(sessionId);
            if(lobby is null)
            {
                return Errors.RoomNotFound(sessionId);
            }

            return lobby.Settings;
        }

        public Result<LobbySettings> SetRole(int sessionId, RoleSignature role, int count)
        {
            if(role == RoleSignature.GENERAL_DIRECTOR)
            {
                return new Error(ErrorType.VALIDATION, ErrorMessages.OneDirectorRequired);
            }

            LobbySettings? updatedSettings;
            bool success = sessionRepository.TryUpdateSettings(sessionId,
                settings =>
                {
                    IDictionary<RoleSignature, int> rolePool = settings.RolePool;
                    if(count <= 0)
                    {
                        rolePool.Remove(role);
                    }
                    else
                    {
                        rolePool[role] = count;
                    }

                    return settings with
                    {
                        RolePool = rolePool
                    };
                },
                out updatedSettings);

            if(!success || updatedSettings is null)
            {
                return new Error(ErrorType.VALIDATION, ErrorMessages.UnableChangeSettings);
            }

            return updatedSettings;
        }

        public Result<LobbySettings> ClearRoles(int sessionId)
        {
            LobbySettings? updatedSettings;
            bool success = sessionRepository.TryUpdateSettings(sessionId,
                settings =>
                {
                    var clearedRolePool = new Dictionary<RoleSignature, int>
                    {
                        [RoleSignature.GENERAL_DIRECTOR] = 1
                    };
                    return settings with
                    {
                        RolePool = clearedRolePool
                    };
                },
                out updatedSettings);

            if(!success || updatedSettings is null)
            {
                return new Error(ErrorType.VALIDATION, ErrorMessages.UnableChangeSettings);
            }

            return updatedSettings;
        }

        public async Task<Result<AggregateValidationDTO>> StartSessionAsync(int sessionId)
        {
            Result<IEnumerable<UserRoomDisplayDTO>> usersResult = roomService.GetUsers(sessionId);
            if(!usersResult.IsSuccess)
            {
                return usersResult.Error!;
            }

            ParanoiaLobby? lobby = sessionRepository.GetLobby(sessionId);
            if(lobby is null)
            {
                return Errors.RoomNotFound(sessionId);
            }

            UserRoomDisplayDTO[] users = usersResult.Value!.ToArray();

            SettingsValidation validation = lobby.Validate(users.Length);
            if(!validation.ValidationPassed)
            {
                ICollection<string> errors = new List<string>();

                if(!validation.MinEmployeesValid)
                {
                    string error = string.Format(ErrorMessages.MinimumEmployeesRequired, GameEngine.MIN_PLAYERS);
                    errors.Add(error);
                }

                if(!validation.HeadcountMatch)
                {
                    string error = string.Format(ErrorMessages.HeadcountMismatch,
                        lobby.Settings.RolePool.AsReadOnly().Values.Sum(),
                        users.Length);
                    errors.Add(error);
                }

                if(!validation.MinFactionsValid)
                {
                    errors.Add(ErrorMessages.TwoFactionsRequired);
                }

                if(!validation.GeneralDirectorValid)
                {
                    errors.Add(ErrorMessages.OneDirectorRequired);
                }

                if(errors.Count == 0)
                {
                    throw new NotSupportedException(
                        $"Seems like {nameof(SettingsValidation)} not handled correctly.");
                }

                return new AggregateValidationDTO
                {
                    IsValid = validation.ValidationPassed,
                    Errors = errors
                };
            }

            // Validation passed
            IReadOnlyDictionary<RoleSignature, int> rolesPool = lobby.Settings.RolePool.AsReadOnly();
            List<RoleSignature> unorderedRoles = new List<RoleSignature>();
            foreach(KeyValuePair<RoleSignature, int> kvp in rolesPool)
            {
                for(int i = 0; i < kvp.Value; i++)
                {
                    unorderedRoles.Add(kvp.Key);
                }
            }

            RoleSignature[] shuffledRoles = unorderedRoles.ToArray();
            Random.Shared.Shuffle(shuffledRoles);

            long[] playerIds = users.Select(user => user.Id)
                .ToArray();
            PlayerDomain[] domains = new PlayerDomain[playerIds.Length];

            for(int i = 0; i < playerIds.Length; i++)
            {
                Role role = shuffledRoles[i].MakeGameRole();
                Player logicPlayer = new Player(playerIds[i], role);
                string username = users[i].Nickname;
                domains[i] = new PlayerDomain(username, logicPlayer);
            }

            ParanoiaSession session = new ParanoiaSession(sessionId, lobby.HostId, domains, hubContext);
            if(!sessionRepository.TryCreateSession(session))
            {
                return new Error(ErrorType.CONFLICT,
                    string.Format(ServerErrors.SessionAlreadyStarted, sessionId));
            }

            InitialGameStateDTO dto = new InitialGameStateDTO
            {
                SessionId = sessionId,
                HostId = session.HostId,
                GeneralDirectorId = session.Engine.GeneralDirector.Owner!.Id
            };

            // Notify all players in lobby that game has started
            string groupName = HubHelper.MapGroupName(sessionId);
            await hubContext.Clients.Group(groupName).SendAsync("ParanoiaGameStarted", dto);

            roomService.ForbidJoining(sessionId);

            return new AggregateValidationDTO
            {
                IsValid = true,
                Errors = Enumerable.Empty<string>()
            };
        }

        public Result<GameStateDTO> GetGameState(int sessionId)
        {
            ParanoiaSession? session = sessionRepository.GetSession(sessionId);
            if(session is null)
            {
                return Errors.SessionNotFound(sessionId);
            }

            lock(session.SyncRoot)
            {
                PlayerStateDTO[] playersDto = new PlayerStateDTO[session.PlayerDomains.Length];
                for(int i = 0; i < session.PlayerDomains.Length; i++)
                {
                    PlayerStateDTO playerDto = new PlayerStateDTO
                    {
                        Id = session.PlayerDomains[i].Id,
                        IsFired = session.PlayerDomains[i].GameRepresentation.IsAlive
                    };
                    playersDto[i] = playerDto;
                }

                GameStateDTO dto = new GameStateDTO
                {
                    FiscalDay = session.Engine.Day,
                    Stage = session.Engine.CurrentCycle.MapStage(),
                    GeneralDirectorId = session.Engine.GeneralDirector.Owner!.Id,
                    Players = playersDto
                };

                return dto;
            }
        }

        public Result<PlayerSelfStateDTO> GetPlayerSelfState(long userId, int sessionId)
        {
            ParanoiaSession? session = sessionRepository.GetSession(sessionId);
            if(session is null)
            {
                return Errors.SessionNotFound(sessionId);
            }

            lock(session.SyncRoot)
            {
                PlayerDomain? playerDomain = session.PlayerDomains.FirstOrDefault(p => p.Id == userId);
                if(playerDomain is null)
                {
                    return Errors.PlayerNotFoundInRoom(userId, sessionId);
                }

                PlayerSelfStateDTO dto = new PlayerSelfStateDTO
                {
                    IsFired = playerDomain.GameRepresentation.IsAlive,
                    Role = playerDomain.GameRepresentation.Role.IntoSignature(),
                    Tokens = (playerDomain.GameRepresentation.Role as AnticrisisManager)?.Items
                };

                return dto;
            }
        }
        public async Task SubmitIntroReadyAsync(long userId, int sessionId)
        {
            ParanoiaSession? session = sessionRepository.GetSession(sessionId);
            if(session is null)
                return;

            await session.HandleIntroReadyAsync(userId);
        }

        public async Task<Result> SubmitActionAsync(PlayerActionRequest req)
        {
            return await playerActionDispatcher.DispatchAsync(req);
        }

        public async Task<Result> SendChatMessageAsync(long userId, int sessionId, ChatScope scope, string message)
        {
            ParanoiaSession? session = sessionRepository.GetSession(sessionId);
            if(session is null)
            {
                return Errors.SessionNotFound(sessionId);
            }

            PlayerDomain? domain = session.PlayerDomains.FirstOrDefault(d => d.Id == userId);
            if(domain is null)
            {
                return Errors.PlayerNotFoundInRoom(userId, sessionId);
            }

            bool allowedSend = false;
            if(scope == ChatScope.GENERAL_ALIVE && domain.GameRepresentation.IsAlive)
            {
                allowedSend = true;
            }

            if(scope == ChatScope.FIRED && !domain.GameRepresentation.IsAlive)
            {
                allowedSend = true;
            }

            if(domain.GameRepresentation.Role.GetChatScopeAttributes()
                .Any(attr => attr.CanWrite && attr.Scope == scope))
            {
                allowedSend = true;
            }

            if(!allowedSend)
            {
                return new Error(ErrorType.FORBIDDEN, ErrorMessages.InvalidChatScope);
            }

            string groupName = HubHelper.MapGroupName(sessionId);
            await hubContext.Clients.Group(groupName).SendAsync("ParanoiaChatReceived", domain.Username, scope, message);

            return Result.Success();
        }
    }
}