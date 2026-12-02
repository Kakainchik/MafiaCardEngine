using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class PoliticalStrategistTests
    {
        [TestMethod]
        public void PoliticalStrategist_ControlsExecutorAndRetargetsTheirAction()
        {
            var role = new PoliticalStrategist();
            var controlledPlayer = new Player(2, new SystemAdministrator());
            var chosenTarget = new Clerk();

            ParanoiaRoleTestHelpers.AssertAbility<ControlAbility>(role, controlledPlayer.Role, chosenTarget);
            ParanoiaRoleTestHelpers.AssertTeam(role, Team.SINGLES);
        }

        [TestMethod]
        public void PoliticalStrategist_RetargetsSystemAdministratorDuringOvertime()
        {
            var role = new PoliticalStrategist();
            var systemAdministrator = new SystemAdministrator();
            var originalTarget = new Clerk();
            var chosenTarget = new Intern();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(
                role, systemAdministrator, originalTarget, chosenTarget);
            Player strategist = players.Single(player => player.Role == role);
            Player administrator = players.Single(player => player.Role == systemAdministrator);
            Player original = players.Single(player => player.Role == originalTarget);
            Player chosen = players.Single(player => player.Role == chosenTarget);

            overtime.ConfirmAction(strategist, administrator, chosen);
            overtime.ConfirmAction(administrator, original);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var control = morning.ActionLogs.Single(action => action.Action == ActionType.CONTROL);
            var block = morning.ActionLogs.Single(action => action.Action == ActionType.BLOCK);
            Assert.IsTrue(control.Success);
            Assert.AreSame(systemAdministrator, control.Target);
            Assert.IsTrue(block.Success);
            Assert.AreSame(chosenTarget, block.Target);
            Assert.IsTrue(originalTarget.IsAlive);
            Assert.IsTrue(chosenTarget.IsAlive);
        }
    }
}
