using GameLogic.Exceptions;
using GameLogic.Extensions;
using GameLogic.ParanoiaCorp.Roles;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Cycles;

namespace GameLogic.ParanoiaCorp
{
    public class GameEngine
    {
        private const string LACK_PLAYERS_ERROR = "Too few players. Minimum is 4.";
        private const string UNIQUE_ROLES_ERROR = "There are more than one certain type unique role.";

        public const int MIN_PLAYERS = 4;

        /// <summary>
        /// The number of the current day in the game.
        /// </summary>
        public int Day { get; internal set; }

        /// <summary>
        /// List of the roles in this game.
        /// </summary>
        public Player[] Players { get; }
        public GeneralDirector GeneralDirector { get; }
        public ICycle CurrentCycle { get; private set; }
        public IList<EndGameRoundHistory> History { get; }

        public List<Player> AlivePlayers => Players.Where(p => p.IsAlive && p.Role is not Roles.GeneralDirector).ToList();

        public GameEngine(Player[] players, InitialCycle initialCycle)
        {
            //Check on required roles
            if(!players.Any(p => p.Role is GeneralDirector))
            {
                throw new InitializingGameException("The game requires exactly one General Director.");
            }

            //Check on unique roles
            IEnumerable<Role> uniqueRoles = players
                .Select<Player, Role>(p => p.Role)
                .Where<Role>(r => r.IsUniqie());

            if(uniqueRoles.OfType<GeneralDirector>().Count() > 1)
            {
                throw new InitializingGameException(UNIQUE_ROLES_ERROR);
            }
            if(uniqueRoles.OfType<AlumniManager>().Count() > 1)
            {
                throw new InitializingGameException(UNIQUE_ROLES_ERROR);
            }
            if(uniqueRoles.OfType<StartupFounder>().Count() > 1)
            {
                throw new InitializingGameException(UNIQUE_ROLES_ERROR);
            }
            if(uniqueRoles.OfType<ShadowDirector>().Count() > 1)
            {
                throw new InitializingGameException(UNIQUE_ROLES_ERROR);
            }

            //Check on minimum players
            if(players.Length < MIN_PLAYERS)
            {
                throw new InitializingGameException(LACK_PLAYERS_ERROR);
            }

            History = new List<EndGameRoundHistory>();

            GeneralDirector = (GeneralDirector)players.Single(p => p.Role is GeneralDirector).Role;
            Players = players;

            initialCycle.Engine = this;
            CurrentCycle = initialCycle;

            IEnumerable<AnticrisisManager> anticrisisManagerRoles = players.Select(p => p.Role).OfType<AnticrisisManager>();
            int itemsCount = (int)(players.Length / 4) + 1;
            foreach(AnticrisisManager anticrisisManager in anticrisisManagerRoles)
            {
                anticrisisManager.Items = itemsCount;
            }
        }

        public void NextTurn()
        {
            CurrentCycle = CurrentCycle.NextCycle();
        }
    }

    public class EndGameRoundHistory
    {
        public int Turn { get; set; }
        public long? FiredPlayer { get; set; }
        public long[]? CandidatesForFiring { get; set; }
        public IList<EndGameOvernightHistory>? OvertimeActions { get; set; }
    }

    public record class EndGameOvernightHistory
    {
        public required long Executor { get; set; }
        public required Type ExecutorRoleType { get; set; }
        public required long[] Targets { get; set; }
    }
}