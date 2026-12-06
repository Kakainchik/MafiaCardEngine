using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class AnticrisisManagerTests
    {
        [TestMethod]
        public void AnticrisisManager_ConsumesItemForTokenFireAndUsesIdleWhenEmpty()
        {
            var role = new AnticrisisManager { Items = 1 };
            var target = new Clerk();

            IAbility ability = role.GetAbility(1, target);
            Assert.IsInstanceOfType(ability, typeof(TokenFireAbility));
            Assert.AreEqual(0, role.Items);
            Assert.AreSame(target, ability.Targets[0]);

            Assert.IsInstanceOfType(role.GetAbility(1, target), typeof(IdleAbility));
            Assert.AreEqual(0, role.Items);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.CORPORATION);
        }

        [TestMethod]
        public void AnticrisisManager_FiresTargetDuringOvertime()
        {
            var role = new AnticrisisManager();
            var targetRole = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, targetRole);
            Player manager = players.Single(player => player.Role == role);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(manager, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.AreEqual(ActionType.KILL, action.Action);
            Assert.AreSame(targetRole, action.Target);
            Assert.IsTrue(action.Success);
            Assert.IsFalse(target.Role.IsAlive);
            Assert.IsTrue(target.IsAlive);
            Assert.AreEqual(1, role.Items);
        }
    }
}