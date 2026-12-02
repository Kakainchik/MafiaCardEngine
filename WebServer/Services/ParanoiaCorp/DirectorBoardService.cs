using WebServer.Filters;
using WebServer.Helpers;
using WebServer.Model.Game;
using WebServer.Model.ParanoiaCorp;
using WebServer.Shared.ParanoiaCorp.Contracts;
using WebServer.Shared.ParanoiaCorp.Model;
using WebServer.Shared.ParanoiaCorp.Resources;

namespace WebServer.Services.ParanoiaCorp
{
    public class DirectorBoardService : IPlayerActionHandler<SelectCandidateRequest>
    {
        private readonly IGameRequestContext gameContext;
        private readonly IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation> gameRepository;

        public DirectorBoardService(IGameRequestContext gameContext,
            IGameSessionRepository<ParanoiaLobby, ParanoiaSession, LobbySettings, SettingsValidation> gameRepository)
        {
            this.gameContext = gameContext;
            this.gameRepository = gameRepository;
        }

        public async Task<Result> HandleAsync(SelectCandidateRequest request)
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

            bool result = await session.HandleDirectorSelectCandidateAsync(gameContext.UserId, request.TargetId);
            if(!result)
            {
                return new Error(ErrorType.VALIDATION, ErrorMessages.CandidateCannotBeSelected);
            }
            else
            {
                return Result.Success();
            }
        }
    }
}