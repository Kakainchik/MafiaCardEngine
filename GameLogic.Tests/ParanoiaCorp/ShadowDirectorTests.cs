using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class ShadowDirectorTests
    {
        [TestMethod]
        public void ShadowDirector_RecruitsSelectedTarget()
        {
            var role = new ShadowDirector();
            var target = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<RecruiterAbility>(role, target);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.SYNDICATE);
        }

        [TestMethod]
        public void ShadowDirector_RecruitsSystemAdministratorIntoSyndicateDuringOvertime()
        {
            var role = new ShadowDirector();
            var targetRole = new SystemAdministrator();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, targetRole);
            Player director = players.Single(player => player.Role == role);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(director, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.AreEqual(ActionType.RECRUIT, action.Action);
            Assert.AreSame(targetRole, action.Target);
            Assert.IsTrue(action.Success);
            Assert.IsInstanceOfType(target.Role, typeof(Hacker));
            ParanoiaRoleTestHelpers.AssertTeam(target.Role, Team.SYNDICATE);
        }
    }
}
