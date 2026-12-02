using GameLogic.Exceptions;
using GameLogic.ParanoiaCorp;
using GameLogic.ParanoiaCorp.Cycles;
using GameLogic.ParanoiaCorp.Roles;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Extensions;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class ParanoiaEngineTests
    {
        [TestMethod]
        public void GameEngine_ThrowsException_WhenNoGeneralDirector()
        {
            var players = new[]
            {
                new Player(1, new SystemAdministrator()),
                new Player(2, new Auditor())
            };

            var intro = new IntroductoryDayCycle();
            Assert.ThrowsException<InitializingGameException>(() => new GameEngine(players, intro));
        }

        [TestMethod]
        public void GameEngine_ThrowsException_WhenFewerThanMinPlayers()
        {
            var players = new[]
            {
                new Player(1, new GeneralDirector())
            };

            var intro = new IntroductoryDayCycle();
            Assert.ThrowsException<InitializingGameException>(() => new GameEngine(players, intro));
        }

        [TestMethod]
        public void GameEngine_InitializesCorrectly_WithValidPlayers()
        {
            var director = new Player(1, new GeneralDirector());
            var sysadmin = new Player(2, new SystemAdministrator());
            var hacker = new Player(3, new Hacker());

            var players = new[] { director, sysadmin, hacker };
            var intro = new IntroductoryDayCycle();
            var engine = new GameEngine(players, intro);

            Assert.IsNotNull(engine.GeneralDirector);
            Assert.AreEqual(1L, director.Id);
            Assert.AreEqual(2, engine.AlivePlayers.Count);
            Assert.IsInstanceOfType(engine.CurrentCycle, typeof(IntroductoryDayCycle));
        }

        [TestMethod]
        public void GameEngine_SetsAnticrisisManagerItems_ProportionalToPlayerCount()
        {
            var director = new Player(1, new GeneralDirector());
            var manager = new Player(2, new AnticrisisManager());
            var players = new[]
            {
                director,
                manager,
                new Player(3, new SystemAdministrator()),
                new Player(4, new Auditor())
            };

            var intro = new IntroductoryDayCycle();
            var engine = new GameEngine(players, intro);

            var managerRole = (AnticrisisManager)manager.Role;
            // 4 players / 4 + 1 = 2 items
            Assert.AreEqual(2, managerRole.Items);
        }

        [TestMethod]
        public void ParanoiaRoles_HaveExpectedTeams()
        {
            var director = new GeneralDirector();
            var sysadmin = new SystemAdministrator();
            var hacker = new Hacker();
            var founder = new StartupFounder();
            var outsourcer = new Outsourcer();
            var strategist = new PoliticalStrategist();
            var raider = new Raider();

            Assert.AreEqual(Team.CORPORATION, director.GetTeam());
            Assert.AreEqual(Team.CORPORATION, sysadmin.GetTeam());
            Assert.AreEqual(Team.SYNDICATE, hacker.GetTeam());
            Assert.AreEqual(Team.STARTUP, founder.GetTeam());
            Assert.AreEqual(Team.OUTSOURCE, outsourcer.GetTeam());
            Assert.AreEqual(Team.SINGLES, strategist.GetTeam());
            Assert.AreEqual(Team.SINGLES, raider.GetTeam());
        }

        [TestMethod]
        public void IntroductoryCycle_TransitionsTo_OvertimeCycle()
        {
            var director = new Player(1, new GeneralDirector());
            var sysadmin = new Player(2, new SystemAdministrator());
            var hacker = new Player(3, new Hacker());
            var players = new[] { director, sysadmin, hacker };

            var intro = new IntroductoryDayCycle();
            var engine = new GameEngine(players, intro);

            engine.NextTurn();
            Assert.IsInstanceOfType(engine.CurrentCycle, typeof(OvertimeCycle));
        }
    }
}
