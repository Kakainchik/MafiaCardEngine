using GameLogic.Attributes;
using GameLogic.ClassicMafia.Cycles.Night.Abilities;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// The role of a security specialist. Belongs to <see cref="Team.CORPORATION">Corporation</see>.
    /// During overtime, he can block a single target. The target cancels all their actions.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [Team(Team.CORPORATION)]
    public class SecuritySpecialist : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new InvestigateAbility(this, targets[0]);
        }
    }
}