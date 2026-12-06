using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class LayoffCandidateTests
    {
        [TestMethod]
        public void LayoffCandidate_ChangesToOutsourcerWhenFiredOvernight()
        {
            var attackerRole = new MasterOfCompromising();
            var candidateRole = new LayoffCandidate();
            var (engine, players, overtime) = ParanoiaRoleTestHelpers.StartOvertime(attackerRole, candidateRole);
            Player attacker = players.Single(player => player.Role == attackerRole);
            Player candidate = players.Single(player => player.Role == candidateRole);

            overtime.ConfirmAction(attacker, candidate);
            var morning = ParanoiaRoleTestHelpers.ResolveOvertime(engine, overtime);

            var kill = morning.ActionLogs.Single(action => action.Action == ActionType.KILL);
            var transformation = morning.ActionLogs.Single(action => action.Action == ActionType.RESSURECT);
            Assert.AreSame(candidateRole, kill.Target);
            Assert.AreSame(candidateRole, transformation.Target);
            Assert.IsTrue(kill.Success);
            Assert.IsTrue(transformation.Success);
            Assert.IsInstanceOfType(candidate.Role, typeof(Outsourcer));
            Assert.IsTrue(candidate.IsAlive);
            ParanoiaRoleTestHelpers.AssertTeam(candidate.Role, Team.OUTSOURCE);
        }
    }
}