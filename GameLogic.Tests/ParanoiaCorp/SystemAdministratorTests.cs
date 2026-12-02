using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class SystemAdministratorTests
    {
        [TestMethod]
        public void SystemAdministrator_BlocksSelectedTarget()
        {
            var role = new SystemAdministrator();
            var target = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<BlockAbility>(role, target);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.CORPORATION);
        }

        [TestMethod]
        public void SystemAdministrator_BlocksTargetDuringOvertime()
        {
            var role = new SystemAdministrator();
            var targetRole = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, targetRole);
            Player administrator = players.Single(player => player.Role == role);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(administrator, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.AreEqual(ActionType.BLOCK, action.Action);
            Assert.AreSame(targetRole, action.Target);
            Assert.IsTrue(action.Success);
            Assert.IsTrue(target.Role.IsAlive);
        }
    }
}
