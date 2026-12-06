using GameLogic;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Cycles;
using GameLogic.ParanoiaCorp.Extensions;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using WebServer.Helpers;
using WebServer.Hubs;
using WebServer.Model.Game;
using WebServer.Shared.ParanoiaCorp.Extensions;
using WebServer.Shared.ParanoiaCorp.Model;

namespace WebServer.Model.ParanoiaCorp
{
    public class ParanoiaSession
    {
        private readonly IHubContext<ParanoiaHub> hubContext;

        private bool isGameEnded = false;

        private ConcurrentDictionary<long, bool> playersReadiness = new();
        private IList<Memo> postpondedMemos = new List<Memo>();

        public readonly Lock SyncRoot = new Lock();

        public int SessionId { get; }
        public long HostId { get; }
        public PlayerDomain[] PlayerDomains { get; }
        public GameEngine Engine { get; }

        public ParanoiaSession(int sessionId,
            long hostId,
            PlayerDomain[] players,
            IHubContext<ParanoiaHub> hubContext)
        {
            SessionId = sessionId;
            HostId = hostId;
            PlayerDomains = players;
            this.hubContext = hubContext;

            Player[] logicPlayers = players.Select(pd => pd.GameRepresentation)
                .ToArray();
            InitialCycle initialCycle = new IntroductoryDayCycle();
            Engine = new GameEngine(logicPlayers, initialCycle);

            for(int i = 0; i < players.Length; i++)
            {
                playersReadiness.TryAdd(logicPlayers[i].Id, false);
            }
        }

        public event EventHandler? GameEnded;

        public async Task HandleIntroReadyAsync(long userId)
        {
            bool stateChanged = false;
            bool turnAdvanced = false;

            lock(SyncRoot)
            {
                if(Engine.CurrentCycle is not IntroductoryDayCycle intro)
                    return;

                Player? p = Engine.Players.FirstOrDefault(x => x.Id == userId);
                if(p == null)
                    return;

                intro.SetPlayerReady(p);
                if(!playersReadiness[p.Id])
                {
                    playersReadiness[p.Id] = true;
                    stateChanged = true;
                }

                if(intro.CanFinish())
                {
                    Engine.NextTurn();
                    turnAdvanced = true;
                }
            }

            string groupName = HubHelper.MapGroupName(SessionId);
            if(stateChanged)
            {
                ReadinessDTO readinessDTO = new ReadinessDTO
                {
                    PlayersReady = playersReadiness.Count(p => p.Value),
                    TotalPlayers = Engine.Players.Length
                };
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaReadinessChanged", readinessDTO);
            }
            
            if(turnAdvanced)
            {
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaStageChanged");
                playersReadiness.Clear();
            }
        }

        public async Task HandleOvertimeActionAsync(long userId,
            long[] targets,
            bool isSkip,
            int? selectedAbility = null)
        {
            bool turnAdvanced = false;
            PostmanPresenter? postman = null;
            int totalAlive;

            lock(SyncRoot)
            {
                if(Engine.CurrentCycle is not OvertimeCycle overtime)
                    return;

                Player? p = Engine.Players.FirstOrDefault(x => x.Id == userId);
                if(p == null || !p.IsAlive)
                    return;

                // Once the player confirmed readiness the choice is locked
                if(playersReadiness.ContainsKey(userId))
                    return;

                totalAlive = Engine.AlivePlayers.Count;

                playersReadiness.TryAdd(userId, true);
                overtime.SetPlayerReady(p);

                if(!isSkip || targets.Length > 0)
                {
                    IRoleOwner[] targetOwners = targets
                       .Select(tId => Engine.AlivePlayers.FirstOrDefault(x => x.Id == tId))
                       .Cast<IRoleOwner>()
                       .ToArray();

                    // Non-executor roles cannot submit any overtime actions
                    if(p.Role.GetExecutorType() == GameLogic.Attributes.ExecutorType.NONE)
                        return;

                    if(selectedAbility.HasValue)
                    {
                        // For example, PingAbility has the parameter 'selected ability'
                        overtime.ConfirmAction(p, selectedAbility.Value, targetOwners);
                    }
                    else
                    {
                        overtime.ConfirmAction(p, targetOwners);
                    }
                }

                if(overtime.CanFinish())
                {
                    Engine.NextTurn();
                    postman = ObtainPostman();
                    turnAdvanced = true;
                }
            }

            ReadinessDTO readinessDTO = new ReadinessDTO
            {
                PlayersReady = playersReadiness.Count(p => p.Value),
                TotalPlayers = totalAlive
            };
            string groupName = HubHelper.MapGroupName(SessionId);
            await hubContext.Clients.Group(groupName).SendAsync("ParanoiaReadinessChanged", readinessDTO);

            if(turnAdvanced)
            {
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaStageChanged");
                playersReadiness.Clear();
            }

            // The game has not ended, broadcast memos
            if(postman != null)
            {
                // Send private memos separately
                Task[] privateGroupedTasks = postman.PrivateMemos.Concat(postpondedMemos)
                    .GroupBy(
                        key => key.Receiver,
                        val => new { val.Info, val.Target })
                    .Select(group => (Id: group.Key, Item: group.ToArray()))
                    .Select(group =>
                        hubContext.Clients.User(group.Id.ToString()).SendAsync("PrivateMemosReceived", group.Item))
                    .ToArray();

                await Task.WhenAll(privateGroupedTasks);

                // Send public news as a bunch of enum signatures
                await hubContext.Clients.Group(groupName).SendAsync("PublicNewsReceived", postman.PublicNews);

                // Previous postponded memos broadcasted
                postpondedMemos = postman.PostponedMemos;
            }
        }

        public async Task HandleDirectorStartBoardAsync(long userId)
        {
            bool turnAdvanced = false;
            BoardDataDTO? boardDataDTO = null;
            EndGameHistoryDTO endgameDTO = default;

            lock(SyncRoot)
            {
                if(Engine.CurrentCycle is not MorningCycle morning)
                    return;

                if(Engine.GeneralDirector.Owner!.Id != userId)
                    return;

                morning.SetDirectorReady();

                if(morning.CanFinish())
                {
                    Engine.NextTurn();
                    turnAdvanced = true;

                    if(Engine.CurrentCycle is DirectorBoardCycle board)
                    {
                        boardDataDTO = new BoardDataDTO
                        {
                            Candidates = board.CandidatesForFiring.Select(c => c.Id)
                                .ToArray(),
                            VetoLeft = Engine.GeneralDirector.VetoCount,
                            CanSkip = board.CanSkipTurn
                        };
                    }
                    else if(Engine.CurrentCycle is EndGameCycle endgame)
                    {
                        isGameEnded = true;

                        IList<EndGameRoundHistory> sourceRounds = endgame.EndGameHistory.Rounds;
                        EndGameHistoryDTO.RoundHistory[] rounds = new EndGameHistoryDTO.RoundHistory[sourceRounds.Count];

                        for(int r = 0; r < rounds.Length; r++)
                        {
                            EndGameRoundHistory item = sourceRounds[r];

                            EndGameHistoryDTO.OvertimeHistory[] actions;
                            if(item.OvertimeActions is not null)
                            {
                                actions = new EndGameHistoryDTO.OvertimeHistory[item.OvertimeActions.Count];
                                for(int i = 0; i < actions.Length; i++)
                                {
                                    EndGameOvernightHistory action = item.OvertimeActions[i];
                                    actions[i] = new EndGameHistoryDTO.OvertimeHistory
                                    {
                                        Executor = action.Executor,
                                        ExecutorRole = action.ExecutorRoleType.IntoSignature(),
                                        Targets = action.Targets
                                    };
                                }
                            }
                            else
                            {
                                actions = Array.Empty<EndGameHistoryDTO.OvertimeHistory>();
                            }

                            rounds[r] = new EndGameHistoryDTO.RoundHistory
                            {
                                FiscalDay = item.Turn,
                                FiredPlayer = item.FiredPlayer,
                                CandidatesForFiring = item.CandidatesForFiring,
                                OvertimeActions = actions
                            };
                        }

                        endgameDTO = new EndGameHistoryDTO
                        {
                            Winner = endgame.EndGameHistory.Winner,
                            Rounds = rounds
                        };
                    }
                }
            }

            string groupName = HubHelper.MapGroupName(SessionId);
            if(turnAdvanced)
            {
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaStageChanged");
            }

            if(boardDataDTO != null)
            {
                // Curent cycle is director board
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaBoardDataReceived", boardDataDTO);
            }

            if(isGameEnded)
            {
                // Curent cycle is endgame
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaGameEnded", endgameDTO);
                this.GameEnded?.Invoke(this, EventArgs.Empty);
            }
        }

        public async Task<bool> HandleDirectorSelectCandidateAsync(long userId, long targetId)
        {
            lock(SyncRoot)
            {
                if(Engine.CurrentCycle is not DirectorBoardCycle board)
                    return false;

                if(Engine.GeneralDirector.Owner!.Id != userId)
                    return false;

                Player? candidate = Engine.AlivePlayers.FirstOrDefault(c => c.Id == targetId);
                if(candidate == null)
                    return false;

                if(board.CanSkipTurn || board.CandidatesForFiring.Any(c => c.Id == targetId))
                {
                    board.ChooseCandidate(candidate);
                }
                else
                {
                    return false;
                }
            }

            string groupName = HubHelper.MapGroupName(SessionId);
            await hubContext.Clients.Group(groupName).SendAsync("ParanoiaCandidateChanged", targetId);
            return true;
        }

        public async Task HandleDirectorFireAsync(long userId)
        {
            bool turnAdvanced = false;
            long? electedCandidate = null;

            lock(SyncRoot)
            {
                if(Engine.CurrentCycle is not DirectorBoardCycle board)
                    return;

                if(Engine.GeneralDirector.Owner!.Id != userId)
                    return;

                if(board.CanFinish())
                {
                    Engine.NextTurn();
                    turnAdvanced = true;

                    if(Engine.CurrentCycle is EveningCycle evening)
                    {
                        electedCandidate = evening.Elected.Id;
                    }
                }
            }

            string groupName = HubHelper.MapGroupName(SessionId);
            if(turnAdvanced)
            {
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaStageChanged");
            }

            if(electedCandidate.HasValue)
            {
                // Curent cycle is evening
                await hubContext.Clients.Group(groupName)
                    .SendAsync("ParanoiaCandidateElected", electedCandidate.Value);
            }
        }

        public async Task HandleDirectorSkipAsync(long userId)
        {
            bool turnAdvanced = false;

            lock(SyncRoot)
            {
                if(Engine.CurrentCycle is not DirectorBoardCycle board)
                    return;

                if(Engine.GeneralDirector.Owner!.Id != userId)
                    return;

                if(board.CanFinish())
                {
                    board.ChooseCandidate(null);
                    Engine.NextTurn();
                    turnAdvanced = true;
                }
            }

            if(turnAdvanced)
            {
                string groupName = HubHelper.MapGroupName(SessionId);
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaStageChanged");
            }
        }

        public async Task HandleDirectorUseVetoAsync(long userId)
        {
            bool stateChanged = false;

            lock(SyncRoot)
            {
                if(Engine.CurrentCycle is not DirectorBoardCycle board)
                    return;

                if(Engine.GeneralDirector.Owner!.Id != userId)
                    return;

                // Prevent dublication using veto
                if(!board.VetoUsed)
                {
                    board.UseVeto();
                    stateChanged = true;
                }
            }

            if(stateChanged)
            {
                string groupName = HubHelper.MapGroupName(SessionId);
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaVetoUsed");
            }
        }

        public async Task HandleEveningFinishAsync(long userId)
        {
            bool turnAdvanced = false;

            lock(SyncRoot)
            {
                if(Engine.CurrentCycle is not EveningCycle evening)
                    return;

                if(Engine.GeneralDirector.Owner!.Id != userId)
                    return;

                evening.Fire();

                if(evening.CanFinish())
                {
                    Engine.NextTurn();
                    turnAdvanced = true;
                }
            }

            if(turnAdvanced)
            {
                string groupName = HubHelper.MapGroupName(SessionId);
                await hubContext.Clients.Group(groupName).SendAsync("ParanoiaVetoUsed");
            }
        }

        private PostmanPresenter? ObtainPostman()
        {
            if(Engine.CurrentCycle is not MorningCycle morning)
                return null;

            return LogFacade.ZipLogs(morning.ActionLogs);
        }
    }
}