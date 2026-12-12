using GameLogic.ParanoiaCorp.Roles;
using GameLogic.Interfaces;

namespace GameLogic.ParanoiaCorp.Cycles
{
    public class MorningCycle : ICycle
    {
        private readonly GameEngine engine;

        private bool directorReady = false;
        public IReadOnlyCollection<ActionLog> ActionLogs { get; }

        public MorningCycle(GameEngine engine, IReadOnlyCollection<ActionLog> actionLogs)
        {
            this.engine = engine;
            ActionLogs = actionLogs;

            EndGameRoundHistory roundHistory = new EndGameRoundHistory()
            {
                Turn = engine.Day++,
            };
            engine.History.Add(roundHistory);
        }

        public bool CanFinish()
        {
            return directorReady;
        }

        public ICycle NextCycle()
        {
            // Reset hackers that didn't act in the previous turn
            IEnumerable<Role> inactiveRoles = engine.AlivePlayers.Select(player => player.Role)
                .ExceptBy(ActionLogs.Select(log => log.Executor), role => role);
            IEnumerable<Hacker> inactiveHackers = inactiveRoles.OfType<Hacker>();
            foreach(Hacker hacker in inactiveHackers)
            {
                hacker.DidActionPreviousTurn = false;
                hacker.PreviousTarget = null;
            }

            return new DirectorBoardCycle(engine);
        }

        public void SetDirectorReady()
        {
            directorReady = true;
        }
    }
}