using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class OutsourcerTests
    {
        [TestMethod]
        public void Outsourcer_OffersContractToSelectedTarget()
        {
            var role = new Outsourcer();
            var target = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<ResurrectAbility>(role, target);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.OUTSOURCE);
        }

        [TestMethod]
        public void Outsourcer_RecruitsCompromisedTargetDuringOvertime()
        {
            var role = new Outsourcer();
            var compromiser = new MasterOfCompromising();
            var targetRole = new Intern();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, compromiser, targetRole);
            Player outsourcer = players.Single(player => player.Role == role);
            Player master = players.Single(player => player.Role == compromiser);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(master, target);
            overtime.ConfirmAction(outsourcer, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var kill = morning.ActionLogs.Single(action => action.Action == ActionType.KILL);
            var recruitment = morning.ActionLogs.Single(action => action.Action == ActionType.RESSURECT);
            Assert.IsTrue(kill.Success);
            Assert.IsTrue(recruitment.Success);
            Assert.AreSame(targetRole, kill.Target);
            Assert.AreSame(targetRole, recruitment.Target);
            Assert.IsInstanceOfType(target.Role, typeof(Outsourcer));
            Assert.IsTrue(target.Role.IsAlive);
            Assert.IsTrue(target.IsAlive);
        }
    }
}
