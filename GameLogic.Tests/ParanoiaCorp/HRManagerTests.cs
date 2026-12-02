using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class HRManagerTests
    {
        [TestMethod]
        public void HRManager_ProtectsSelectedEmployee()
        {
            var role = new HRManager();
            var target = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<ProtectAbility>(role, target);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.CORPORATION);
        }

        [TestMethod]
        public void HRManager_ProtectsTargetFromOneCompromiseDuringOvertime()
        {
            var role = new HRManager();
            var compromiser = new MasterOfCompromising();
            var targetRole = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, compromiser, targetRole);
            Player manager = players.Single(player => player.Role == role);
            Player master = players.Single(player => player.Role == compromiser);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(master, target);
            overtime.ConfirmAction(manager, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var kill = morning.ActionLogs.Single(action => action.Action == ActionType.KILL);
            var protection = morning.ActionLogs.Single(action => action.Action == ActionType.PROTECT);
            Assert.IsTrue(kill.Success);
            Assert.IsTrue(protection.Success);
            Assert.AreSame(targetRole, kill.Target);
            Assert.AreSame(targetRole, protection.Target);
            Assert.IsTrue(target.Role.IsAlive);
        }
    }
}