using GameLogic.ParanoiaCorp;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Cycles;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class GeneralDirectorTests
    {
        [TestMethod]
        public void GeneralDirector_CanSelectCandidateAndFireThemThroughBoardAndEvening()
        {
            var (engine, candidate) = CreateEngine();
            candidate.Role.IsAlive = false;
            var board = new DirectorBoardCycle(engine);

            Assert.AreEqual(candidate, board.CandidatesForFiring.Single());
            Assert.IsFalse(board.CanSkipTurn);
            Assert.IsFalse(board.CanFinish());
            CollectionAssert.AreEqual(new[] { candidate.Id }, engine.History.Last().CandidatesForFiring);

            board.ChooseCandidate(candidate);
            Assert.IsTrue(board.CanFinish());
            var evening = (EveningCycle)board.NextCycle();
            Assert.AreSame(candidate, evening.Elected);
            Assert.IsFalse(evening.CanFinish());

            evening.Fire();
            Assert.IsFalse(candidate.IsAlive);
            Assert.IsTrue(evening.CanFinish());
            Assert.AreEqual(candidate.Id, engine.History.Last().FiredPlayer);
        }

        [TestMethod]
        public void GeneralDirector_CanUseOnlyOneVetoPerBoardAndVetoSkipsBoard()
        {
            var (engine, candidate) = CreateEngine();
            candidate.Role.IsAlive = false;
            var board = new DirectorBoardCycle(engine);

            Assert.IsTrue(board.UseVeto());
            Assert.AreEqual(1, engine.GeneralDirector.VetoCount);
            Assert.IsFalse(board.UseVeto());
            Assert.IsTrue(board.CanSkipTurn);
            Assert.IsTrue(board.CanFinish());
            Assert.IsInstanceOfType(board.NextCycle(), typeof(OvertimeCycle));
        }

        [TestMethod]
        public void GeneralDirector_HasTwoVetoesAndCannotVetoAfterTheyAreSpent()
        {
            var (engine, candidate) = CreateEngine();
            candidate.Role.IsAlive = false;
            var firstBoard = new DirectorBoardCycle(engine);
            Assert.IsTrue(firstBoard.UseVeto());
            firstBoard.NextCycle();

            candidate.Role.IsAlive = false;
            var secondBoard = new DirectorBoardCycle(engine);
            Assert.IsTrue(secondBoard.UseVeto());
            Assert.AreEqual(0, engine.GeneralDirector.VetoCount);
            secondBoard.NextCycle();

            candidate.Role.IsAlive = false;
            var thirdBoard = new DirectorBoardCycle(engine);
            Assert.IsFalse(thirdBoard.UseVeto());
            Assert.IsFalse(thirdBoard.CanSkipTurn);
        }

        [TestMethod]
        public void GeneralDirector_HasCorporationTeamAndNoOvertimeAuthority()
        {
            var role = new GeneralDirector();

            ParanoiaRoleTestHelpers.AssertNoOvertimeAbility(role, Team.CORPORATION);
            Assert.AreEqual(2, role.VetoCount);
        }

        private static (GameEngine Engine, Player Candidate) CreateEngine()
        {
            var candidate = new Player(2, new Clerk());
            var engine = new GameEngine(
                new[]
                {
                    new Player(1, new GeneralDirector()),
                    candidate,
                    new Player(3, new Auditor()),
                    new Player(4, new SystemAdministrator())
                },
                new IntroductoryDayCycle());
            engine.NextTurn();
            return (engine, candidate);
        }
    }
}