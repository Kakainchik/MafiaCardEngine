using GameLogic.Interfaces;

namespace GameLogic.ParanoiaCorp.Cycles
{
    public sealed class IntroductoryDayCycle : InitialCycle
    {
        private readonly ISet<Player> playerReadyStatus = new HashSet<Player>();

        public override bool CanFinish()
        {
            return playerReadyStatus.Count == Engine?.Players.Length;
        }

        public override ICycle NextCycle()
        {
            if(Engine == null)
            {
                throw new InvalidOperationException("Engine is not set for the cycle.");
            }

            EndGameRoundHistory roundHistory = new EndGameRoundHistory()
            {
                Turn = Engine.Day++,
            };
            Engine.History.Add(roundHistory);

            return new OvertimeCycle(Engine);
        }

        public void SetPlayerReady(Player player)
        {
            playerReadyStatus.Add(player);
        }
    }
}