using GameLogic.ClassicMafia.Roles;

namespace GameLogic.Tests.ClassicMafia
{
    internal static class PlayerSetups
    {
        internal static List<Player> MinimumPlayersSetup()
        {
            return new List<Player>
            {
                new Player(1L, new Mafia()),//0
                new Player(2L, new Doctor()),//1
                new Player(3L, new Citizen()),//2
                new Player(4L, new Prostitute()),//3
                new Player(5L, new Citizen()),//4
            };
        }

        internal static List<Player> MinimumMafiaCitizenPlayersSetup()
        {
            return new List<Player>
            {
                new Player(1L, new Mafia()),
                new Player(2L, new Citizen()),
                new Player(3L, new Citizen()),
                new Player(4L, new Citizen()),
                new Player(5L, new Citizen()),
            };
        }

        internal static List<Player> LargePlayersSetup()
        {
            return new List<Player>(MinimumPlayersSetup())
            {
                new Player(6L, new Mafia()),//5
                new Player(7L, new Witch()),//6
                new Player(8L, new Driver()),//7
                new Player(9L, new Recruit()),//8
                new Player(10L, new Godfather()),//9
                new Player(11L, new Whore()),//10
                new Player(12L, new Vigilante()),//11
                new Player(13L, new Surgeon()),//12
                new Player(14L, new Policeman()),//13
                new Player(15L, new Detective()),//14
                new Player(16L, new Cultist()),//15
                new Player(17L, new CultusLeader()),//16
                new Player(18L, new SerialKiller()),//17
                new Player(19L, new Zombie()),//18
                new Player(20L, new Cursed())//19
            };
        }
    }
}