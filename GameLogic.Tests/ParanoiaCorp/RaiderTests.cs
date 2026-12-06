using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class RaiderTests
    {
        [TestMethod]
        public void Raider_RandomlyBlocksOrFiresSelectedTarget()
        {
            var role = new Raider();
            var target = new Clerk();

            var ability = role.GetAbility(1, target);

            Assert.IsTrue(ability is BlockAbility or FireAbility);
            Assert.AreSame(role, ability.Holder);
            CollectionAssert.AreEqual(new[] { target }, ability.Targets);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.SINGLES);
        }

        [TestMethod]
        public void Raider_ExecutesRandomBlockOrFireAgainstTargetDuringOvertime()
        {
            var role = new Raider();
            var targetRole = new Clerk();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(role, targetRole);
            Player raider = players.Single(player => player.Role == role);
            Player target = players.Single(player => player.Role == targetRole);

            overtime.ConfirmAction(raider, target);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var action = morning.ActionLogs.Single();
            Assert.IsTrue(action.Action is ActionType.BLOCK or ActionType.KILL);
            Assert.AreSame(targetRole, action.Target);
            Assert.IsTrue(action.Success);
            Assert.AreEqual(action.Action == ActionType.BLOCK, target.Role.IsAlive);
        }
    }
}
