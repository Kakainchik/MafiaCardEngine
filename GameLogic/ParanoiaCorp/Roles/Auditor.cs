using GameLogic.Attributes;
using GameLogic.ClassicMafia.Cycles.Night.Abilities;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// The role of an auditor. Belongs to <see cref="Team.CORPORATION">Corporation</see>.
    /// Every night can study one person, as a result of which will learn one's role completely, will learn it next shift.
    /// Sees the <see cref="ShadowDirector"/> as an existing corporation member.
    /// Sees the <see cref="StartupFounder"/> as an Evangelist.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [Team(Team.CORPORATION)]
    public class Auditor : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new InvestigateAbility(this, targets[0]);
        }
    }
}