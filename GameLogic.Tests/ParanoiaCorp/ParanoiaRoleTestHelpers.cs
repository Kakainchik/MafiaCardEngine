using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Cycles;
using GameLogic.ParanoiaCorp.Extensions;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    internal static class ParanoiaRoleTestHelpers
    {
        public static void AssertTeam(Role role, Team expectedTeam)
        {
            Assert.AreEqual(expectedTeam, role.GetTeam());
        }

        public static void AssertNoOvertimeAbility(Role role, Team expectedTeam)
        {
            AssertTeam(role, expectedTeam);
            Assert.AreEqual(ExecutorType.NONE, role.GetExecutorType());
            Assert.IsFalse(role is IExecutor);
        }

        public static void AssertAbility<TAbility>(Role role, params Role[] targets)
            where TAbility : class, IAbility
        {
            Assert.IsInstanceOfType(role, typeof(IExecutor));
            var executor = (IExecutor)role;
            IAbility ability = executor.GetAbility(1, targets);

            Assert.IsInstanceOfType(ability, typeof(TAbility));
            Assert.AreSame(executor, ability.Holder);
            CollectionAssert.AreEqual(targets, ability.Targets);
        }

        public static (GameEngine Engine, Player[] Players, OvertimeCycle Overtime) StartOvertime(params Role[] roles)
        {
            var gameRoles = roles.ToList();
            while(gameRoles.Count < 3)
            {
                gameRoles.Add(new Intern());
            }

            var players = new[] { new Player(1, new GeneralDirector()) }
                .Concat(gameRoles.Select((role, index) => new Player(index + 2, role)))
                .ToArray();
            var engine = new GameEngine(players, new IntroductoryDayCycle());
            engine.NextTurn();

            return (engine, players, (OvertimeCycle)engine.CurrentCycle);
        }

        public static MorningCycle ResolveOvertime(GameEngine engine, OvertimeCycle overtime)
        {
            foreach(Player player in engine.AlivePlayers)
            {
                overtime.SetPlayerReady(player);
            }

            return (MorningCycle)overtime.NextCycle();
        }
    }
}
