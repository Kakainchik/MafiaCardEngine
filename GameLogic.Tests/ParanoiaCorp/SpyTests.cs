using GameLogic.ClassicMafia.Cycles.Night.Abilities;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class SpyTests
    {
        [TestMethod]
        public void Spy_InvestigatesSelectedTarget()
        {
            var role = new Spy();
            var target = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<InvestigateAbility>(role, target);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.SYNDICATE);
        }

        [TestMethod]
        public void Spy_ReceivesInvestigationResultAfterOvertime()
        {
            var role = new Spy();
            var targetRole = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, targetRole);
            Player spy = players.Single(player => player.Role == role);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(spy, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.AreEqual(ActionType.INVESTIGATE, action.Action);
            Assert.AreSame(targetRole, action.Target);
            Assert.IsTrue(action.Success);
            Assert.AreSame(targetRole, target.Role);
        }
    }
}
