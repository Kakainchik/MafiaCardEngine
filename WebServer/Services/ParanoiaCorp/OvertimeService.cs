using WebServer.Filters;
using WebServer.Helpers;
using WebServer.Model.Game;
using WebServer.Model.ParanoiaCorp;
using WebServer.Shared.ParanoiaCorp.Contracts;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Services.ParanoiaCorp
{
    public class OvertimeService : IPlayerActionHandler<OvertimeActionRequest>,
        IPlayerActionHandler<ParameterizedOvertimeActionRequest>
    {
        private readonly IGameRequestContext gameContext;
        private readonly IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation> gameRepository;

        public OvertimeService(IGameRequestContext gameContext,
            IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation> gameRepository)
        {
            this.gameContext = gameContext;
            this.gameRepository = gameRepository;
        }

        public async Task<Result> HandleAsync(OvertimeActionRequest request)
        {
            if(!gameContext.RoomId.HasValue)
            {
                return Errors.RoomNotExist();
            }

            ParanoiaSession? session = gameRepository.GetSession(gameContext.RoomId.Value);
            if(session == null)
            {
                return Errors.SessionNotFound(gameContext.RoomId.Value);
            }

            await session.HandleOvertimeActionAsync(gameContext.UserId, request.TargetIds, isSkip: false);

            return Result.Success();
        }

        public async Task<Result> HandleAsync(ParameterizedOvertimeActionRequest request)
        {
            if(!gameContext.RoomId.HasValue)
            {
                return Errors.RoomNotExist();
            }

            ParanoiaSession? session = gameRepository.GetSession(gameContext.RoomId.Value);
            if(session == null)
            {
                return Errors.SessionNotFound(gameContext.RoomId.Value);
            }

            await session.HandleOvertimeActionAsync(gameContext.UserId,
                request.TargetIds,
                isSkip: false,
                selectedAbility: request.SelectedAbility);

            return Result.Success();
        }
    }
}