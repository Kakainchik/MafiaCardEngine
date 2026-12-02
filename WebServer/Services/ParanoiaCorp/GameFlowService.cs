using WebServer.Filters;
using WebServer.Helpers;
using WebServer.Model.Game;
using WebServer.Model.ParanoiaCorp;
using WebServer.Shared.ParanoiaCorp.Contracts;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Services.ParanoiaCorp
{
    public sealed class GameFlowService : IPlayerActionHandler<SimplePlayerActionRequest>
    {
        private readonly IGameRequestContext gameContext;
        private readonly IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation> gameRepository;

        public GameFlowService(IGameRequestContext gameContext,
            IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation> gameRepository)
        {
            this.gameContext = gameContext;
            this.gameRepository = gameRepository;
        }

        public async Task<Result> HandleAsync(SimplePlayerActionRequest request)
        {
            if(!gameContext.RoomId.HasValue)
            {
                // TODO: Failure handler
                return new Error(ErrorType.VALIDATION, "");
            }

            ParanoiaSession? session = gameRepository.GetSession(gameContext.RoomId.Value);
            if(session == null)
            {
                return Errors.SessionNotFound(gameContext.RoomId.Value);
            }

            switch(request.ActionType)
            {
                case SubmitPlayerAction.INTRO_READY:
                {
                    await session.HandleIntroReadyAsync(gameContext.UserId);
                    break;
                }
                case SubmitPlayerAction.OVERTIME_SKIP:
                {
                    await session.HandleOvertimeActionAsync(gameContext.UserId, Array.Empty<long>(), isSkip: true);
                    break;
                }
                case SubmitPlayerAction.DIRECTOR_START_BOARD:
                {
                    await session.HandleDirectorStartBoardAsync(gameContext.UserId);
                    break;
                }
                case SubmitPlayerAction.DIRECTOR_FIRE:
                {
                    await session.HandleDirectorFireAsync(gameContext.UserId);
                    break;
                }
                case SubmitPlayerAction.DIRECTOR_VETO:
                {
                    await session.HandleDirectorUseVetoAsync(gameContext.UserId);
                    break;
                }
                case SubmitPlayerAction.DIRECTOR_SKIP:
                {
                    await session.HandleDirectorSkipAsync(gameContext.UserId);
                    break;
                }
                case SubmitPlayerAction.EVENING_FINISH:
                {
                    await session.HandleEveningFinishAsync(gameContext.UserId);
                    break;
                }
            }

            return Result.Success();
        }
    }
}