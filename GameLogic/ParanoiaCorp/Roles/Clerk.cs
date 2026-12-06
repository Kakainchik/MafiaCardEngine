using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model;
using GameLogic.ParanoiaCorp.Model.Abilities;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Role of a clerk. Belongs to <see cref="Team.CORPORATION">Corporation</see>.
    /// No overtime authority.
    /// </summary>
    [Executor(ExecutorType.TARGET, NumberAbilities = 4)]
    [Team(Team.CORPORATION)]
    public class Clerk : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            PingType ping = (PingType)selectAbility;
            return new PingAbility(this, targets[0], ping);
        }
    }
}