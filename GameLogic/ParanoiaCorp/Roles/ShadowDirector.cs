using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Shadow Director role. Belongs to <see cref="Team.SYNDICATE">Syndicate</see>.
    /// During overtime, he can select a target for recruitment into the Syndicate <see cref="Intern">Intern</see> and <see cref="SecuritySpecialist">Security Specialist</see>.
    /// Cannot be compromised at night.
    /// Is Unique.
    /// </summary>
    [Unique]
    [Executor(ExecutorType.TARGET)]
    [ChatScope(ChatScope.SYNDICATE, CanWrite = true)]
    [Team(Team.SYNDICATE)]
    public class ShadowDirector : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility = 1, params ITarget[] targets)
        {
            return new RecruiterAbility(this, targets[0]);
        }
    }
}