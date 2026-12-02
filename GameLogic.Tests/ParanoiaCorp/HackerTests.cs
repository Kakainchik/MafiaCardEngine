using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class HackerTests
    {
        [TestMethod]
        public void Hacker_BlocksNewTargetButCannotRepeatPreviousTarget()
        {
            var role = new Hacker();
            var firstTarget = new Clerk();
            var secondTarget = new Auditor();

            ParanoiaRoleTestHelpers.AssertAbility<BlockAbility>(role, firstTarget);
            role.PreviousTarget = firstTarget;
            Assert.IsInstanceOfType(role.GetAbility(1, firstTarget), typeof(IdleAbility));
            Assert.IsInstanceOfType(role.GetAbility(1, secondTarget), typeof(BlockAbility));
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.SYNDICATE);
        }

        [TestMethod]
        public void Hacker_BlocksTargetAndCancelsTheirOvertimeAction()
        {
            var role = new Hacker();
            var systemAdministrator = new SystemAdministrator();
            var victim = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, systemAdministrator, victim);
            Player hacker = players.Single(player => player.Role == role);
            Player blockedPlayer = players.Single(player => player.Role == systemAdministrator);
            Player victimPlayer = players.Single(player => player.Role == victim);

            overtime.ConfirmAction(hacker, blockedPlayer);
            overtime.ConfirmAction(blockedPlayer, victimPlayer);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.AreEqual(ActionType.BLOCK, action.Action);
            Assert.AreSame(systemAdministrator, action.Target);
            Assert.IsTrue(action.Success);
            Assert.AreSame(systemAdministrator, role.PreviousTarget);
            Assert.IsTrue(role.DidActionPreviousTurn);
            Assert.IsTrue(victimPlayer.Role.IsAlive);
        }
    }
}