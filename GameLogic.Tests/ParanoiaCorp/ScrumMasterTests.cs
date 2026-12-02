using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class ScrumMasterTests
    {
        [TestMethod]
        public void ScrumMaster_SwapsTwoSelectedTargets()
        {
            var role = new ScrumMaster();
            var firstTarget = new Clerk();
            var secondTarget = new Auditor();

            ParanoiaRoleTestHelpers.AssertAbility<SwapAbility>(role, firstTarget, secondTarget);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.CORPORATION);
        }

        [TestMethod]
        public void ScrumMaster_SwapsSystemAdministratorsTargetDuringOvertime()
        {
            var role = new ScrumMaster();
            var systemAdministrator = new SystemAdministrator();
            var firstTarget = new Intern();
            var secondTarget = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(
                role, systemAdministrator, firstTarget, secondTarget);
            Player scrumMaster = players.Single(player => player.Role == role);
            Player administrator = players.Single(player => player.Role == systemAdministrator);
            Player first = players.Single(player => player.Role == firstTarget);
            Player second = players.Single(player => player.Role == secondTarget);

            overtime.ConfirmAction(scrumMaster, first, second);
            overtime.ConfirmAction(administrator, first);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var block = morning.ActionLogs.Single(action => action.Action == ActionType.BLOCK);
            Assert.AreSame(secondTarget, block.Target);
            Assert.IsTrue(block.Success);
            Assert.IsTrue(firstTarget.IsAlive);
            Assert.IsTrue(secondTarget.IsAlive);
            Assert.AreEqual(2, morning.ActionLogs.Count(action => action.Action == ActionType.SWAP));
        }
    }
}
