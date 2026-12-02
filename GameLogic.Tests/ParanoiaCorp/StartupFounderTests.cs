using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class StartupFounderTests
    {
        [TestMethod]
        public void StartupFounder_RecruitsSelectedTarget()
        {
            var role = new StartupFounder();
            var target = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<RecruiterAbility>(role, target);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.STARTUP);
        }

        [TestMethod]
        public void StartupFounder_RecruitsTargetIntoStartupDuringOvertime()
        {
            var role = new StartupFounder();
            var targetRole = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, targetRole);
            Player founder = players.Single(player => player.Role == role);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(founder, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.AreEqual(ActionType.RECRUIT, action.Action);
            Assert.AreSame(targetRole, action.Target);
            Assert.IsTrue(action.Success);
            Assert.IsInstanceOfType(target.Role, typeof(Evangelist));
            ParanoiaRoleTestHelpers.AssertTeam(target.Role, Team.STARTUP);
        }
    }
}
