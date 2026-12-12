using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Extensions;

namespace GameLogic.ParanoiaCorp.Cycles
{
    public class EveningCycle : ICycle
    {
        private readonly GameEngine engine;

        public Player Elected { get; }

        public EveningCycle(GameEngine engine, Player fired)
        {
            this.engine = engine;
            Elected = fired;

            EndGameRoundHistory roundHistory = engine.History.Last();
            roundHistory.FiredPlayer = Elected.Id;
        }

        public void Fire()
        {
            Elected.Kill();
        }

        public bool CanFinish()
        {
            return !Elected.IsAlive;
        }

        public ICycle NextCycle()
        {
            Team? winner;
            bool winnerResolved = ResolveWinner(out winner);

            if(winnerResolved)
            {
                return new EndGameCycle(engine, winner);
            }
            else
            {
                return new OvertimeCycle(engine);
            }
        }

        private bool ResolveWinner(out Team? winner)
        {
            // null means a draw
            winner = null;

            int corporationPlayerNumber = engine.AlivePlayers.Count(p => p.Role.GetTeam() == Team.CORPORATION);
            int syndicatePlayerNumber = engine.AlivePlayers.Count(p => p.Role.GetTeam() == Team.SYNDICATE);
            int startupPlayerNumber = engine.AlivePlayers.Count(p => p.Role.GetTeam() == Team.STARTUP);
            int outsourcePlayerNumber = engine.AlivePlayers.Count(p => p.Role.GetTeam() == Team.OUTSOURCE);
            int singlesPlayerNumber = engine.AlivePlayers.Count(p => p.Role.GetTeam() == Team.SINGLES);
            bool corporationPresent = corporationPlayerNumber > 0;
            bool syndicatePresent = syndicatePlayerNumber > 0;
            bool startupPresent = startupPlayerNumber > 0;
            bool outsourcePresent = outsourcePlayerNumber > 0;
            bool singlesPresent = singlesPlayerNumber > 0;

            int[] data = new[] {
                corporationPlayerNumber,
                syndicatePlayerNumber,
                startupPlayerNumber,
                outsourcePlayerNumber,
                singlesPlayerNumber
            };

            if(data.Sum() == 0)
            {
                winner = null;
                return true;
            }

            // If there is only one faction alive, that faction wins
            bool onlyOneFactionAlive = data.Count(n => n > 0) == 1;
            // If there are more than 2 factions alive, there is no winner yet
            bool moreThanTwoFactionsAlive = data.Count(n => n > 0) > 2;
            if(onlyOneFactionAlive)
            {
                if(corporationPresent)
                {
                    winner = Team.CORPORATION;
                    return true;
                }
                else if(syndicatePresent)
                {
                    winner = Team.SYNDICATE;
                    return true;
                }
                else if(startupPresent)
                {
                    winner = Team.STARTUP;
                    return true;
                }
                else if(outsourcePresent)
                {
                    winner = Team.OUTSOURCE;
                    return true;
                }
                else
                {
                    winner = Team.SINGLES;
                    return true;
                }
            }
            else if(moreThanTwoFactionsAlive)
            {
                return false;
            }
            else
            {
                // If there are exactly 2 factions alive
                int sum = data.Sum();
                if(sum == 2)
                {
                    if(singlesPresent)
                    {
                        winner = Team.SINGLES;
                        return true;
                    }

                    // Corporation always fails in 1 vs 1
                    if(corporationPresent && syndicatePresent)
                    {
                        winner = Team.SYNDICATE;
                        return true;
                    }
                    else if(corporationPresent && startupPresent)
                    {
                        winner = Team.STARTUP;
                        return true;
                    }
                    else
                    {
                        winner = Team.OUTSOURCE;
                        return true;
                    }
                }
                else if(!corporationPresent)
                {
                    // If there are more than 2 players alive, check if one faction has the last player alive
                    // A faction with one player left fails
                    if(syndicatePresent && outsourcePresent)
                    {
                        winner = syndicatePlayerNumber == 1 ? Team.OUTSOURCE : Team.SYNDICATE;
                    }
                    else if(syndicatePresent && startupPresent)
                    {
                        winner = syndicatePlayerNumber == 1 ? Team.STARTUP : Team.SYNDICATE;
                    }
                    else if(startupPresent && outsourcePresent)
                    {
                        winner = startupPlayerNumber == 1 ? Team.OUTSOURCE : Team.STARTUP;
                    }
                    return false;
                }
                else
                {
                    return false;
                }
            }
        }
    }
}