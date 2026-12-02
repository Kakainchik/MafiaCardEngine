using GameLogic.ClassicMafia.Cycles.Night.Abilities;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class SecuritySpecialistTests
    {
        [TestMethod]
        public void SecuritySpecialist_InvestigatesSelectedTarget()
        {
            var role = new SecuritySpecialist();
            var target = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<InvestigateAbility>(role, target);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.CORPORATION);
        }

        [TestMethod]
        public void SecuritySpecialist_ReceivesInvestigationResultAfterOvertime()
        {
            var role = new SecuritySpecialist();
            var targetRole = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, targetRole);
            Player specialist = players.Single(player => player.Role == role);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(specialist, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.AreEqual(ActionType.INVESTIGATE, action.Action);
            Assert.AreSame(targetRole, action.Target);
            Assert.IsTrue(action.Success);
            Assert.AreSame(targetRole, target.Role);
        }
    }
}
