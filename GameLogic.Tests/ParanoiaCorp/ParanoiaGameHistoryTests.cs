using GameLogic.ParanoiaCorp;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Cycles;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class ParanoiaGameHistoryTests
    {
        [TestMethod]
        public void GameHistory_TracksOvertimeActionsThroughMultipleCyclesAndIntoEndgame()
        {
            var director = new Player(1, new GeneralDirector());
            var master = new Player(2, new MasterOfCompromising());
            var systemAdministrator = new Player(3, new SystemAdministrator());
            var clerk = new Player(4, new Clerk());
            var auditor = new Player(5, new Auditor());
            var hacker = new Player(6, new Hacker());
            var engine = new GameEngine(
                new[] { director, master, systemAdministrator, clerk, auditor, hacker },
                new IntroductoryDayCycle());

            engine.NextTurn();
            var firstOvertime = (OvertimeCycle)engine.CurrentCycle;
            firstOvertime.ConfirmAction(master, clerk);
            firstOvertime.ConfirmAction(systemAdministrator, hacker);
            CompleteOvertime(engine, firstOvertime);

            FireCandidate(engine, clerk);

            var secondOvertime = (OvertimeCycle)engine.CurrentCycle;
            secondOvertime.ConfirmAction(master, auditor);
            secondOvertime.ConfirmAction(systemAdministrator, hacker);
            CompleteOvertime(engine, secondOvertime);

            FireCandidate(engine, auditor);

            var thirdOvertime = (OvertimeCycle)engine.CurrentCycle;
            thirdOvertime.ConfirmAction(master, systemAdministrator);
            thirdOvertime.ConfirmAction(systemAdministrator, hacker);
            CompleteOvertime(engine, thirdOvertime);

            FireCandidate(engine, systemAdministrator);

            var fourthOvertime = (OvertimeCycle)engine.CurrentCycle;
            fourthOvertime.ConfirmAction(hacker, master);
            CompleteOvertime(engine, fourthOvertime);
            engine.NextTurn();

            var endGame = engine.CurrentCycle as EndGameCycle;
            Assert.IsNotNull(endGame);
            Assert.AreEqual(Team.SYNDICATE, endGame.EndGameHistory.Winner);
            Assert.AreSame(engine.History, endGame.EndGameHistory.Rounds);
            Assert.AreEqual(5, endGame.EndGameHistory.Rounds.Count);

            var firstRound = endGame.EndGameHistory.Rounds[0];
            Assert.AreEqual(0, firstRound.Turn);
            AssertAction(firstRound, 2, typeof(MasterOfCompromising), 4);
            AssertAction(firstRound, 3, typeof(SystemAdministrator), 6);
            Assert.AreEqual(2, firstRound.OvertimeActions!.Count);

            var secondRound = endGame.EndGameHistory.Rounds[1];
            Assert.AreEqual(1, secondRound.Turn);
            CollectionAssert.AreEqual(new[] { 4L }, secondRound.CandidatesForFiring);
            Assert.AreEqual(4L, secondRound.FiredPlayer);
            AssertAction(secondRound, 2, typeof(MasterOfCompromising), 5);
            AssertAction(secondRound, 3, typeof(SystemAdministrator), 6);
            Assert.AreEqual(2, secondRound.OvertimeActions!.Count);

            var thirdRound = endGame.EndGameHistory.Rounds[2];
            Assert.AreEqual(2, thirdRound.Turn);
            CollectionAssert.AreEqual(new[] { 5L }, thirdRound.CandidatesForFiring);
            Assert.AreEqual(5L, thirdRound.FiredPlayer);
            AssertAction(thirdRound, 2, typeof(MasterOfCompromising), 3);
            AssertAction(thirdRound, 3, typeof(SystemAdministrator), 6);
            Assert.AreEqual(2, thirdRound.OvertimeActions!.Count);

            var fourthRound = endGame.EndGameHistory.Rounds[3];
            Assert.AreEqual(3, fourthRound.Turn);
            AssertAction(fourthRound, 6, typeof(Hacker), 2);
            Assert.AreEqual(1, fourthRound.OvertimeActions!.Count);
        }

        private static void FireCandidate(GameEngine engine, Player candidate)
        {
            engine.NextTurn();
            var board = (DirectorBoardCycle)engine.CurrentCycle;
            CollectionAssert.AreEqual(new[] { candidate }, board.CandidatesForFiring.ToArray());
            board.ChooseCandidate(candidate);
            engine.NextTurn();

            var evening = (EveningCycle)engine.CurrentCycle;
            Assert.AreSame(candidate, evening.Elected);
            evening.Fire();
            engine.NextTurn();
        }

        private static void CompleteOvertime(GameEngine engine, OvertimeCycle overtime)
        {
            foreach(Player player in engine.AlivePlayers)
            {
                overtime.SetPlayerReady(player);
            }

            Assert.IsTrue(overtime.CanFinish());
            engine.NextTurn();
            Assert.IsInstanceOfType(engine.CurrentCycle, typeof(MorningCycle));
        }

        private static void AssertAction(EndGameRoundHistory round, long executor, Type roleType, params long[] targets)
        {
            Assert.IsNotNull(round.OvertimeActions);
            var action = round.OvertimeActions.Single(record => record.Executor == executor);
            Assert.AreEqual(roleType, action.ExecutorRoleType);
            CollectionAssert.AreEqual(targets, action.Targets);
        }
    }
}