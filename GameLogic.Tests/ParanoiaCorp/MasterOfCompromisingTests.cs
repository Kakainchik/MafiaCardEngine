using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class MasterOfCompromisingTests
    {
        [TestMethod]
        public void MasterOfCompromising_CompromisesSelectedTarget()
        {
            var role = new MasterOfCompromising();
            var target = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<CompromiseAbility>(role, target);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.SYNDICATE);
        }

        [TestMethod]
        public void MasterOfCompromising_FiresSelectedTargetDuringOvertime()
        {
            var role = new MasterOfCompromising();
            var targetRole = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, targetRole);
            Player master = players.Single(player => player.Role == role);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(master, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.AreEqual(ActionType.KILL, action.Action);
            Assert.AreSame(targetRole, action.Target);
            Assert.IsTrue(action.Success);
            Assert.IsFalse(target.Role.IsAlive);
        }
    }
}
