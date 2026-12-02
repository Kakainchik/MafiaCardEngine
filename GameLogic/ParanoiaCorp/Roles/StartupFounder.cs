using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Startup founder role. Belongs to <see cref="Team.STARTUP">Startup</see>.
    /// Can recruit someone into the startup every overtime, can't talk to startup members but can hear them.
    /// Can't recruit the <see cref="ShadowDirector"/>.
    /// Is Unique.
    /// </summary>
    [Unique]
    [Executor(ExecutorType.TARGET)]
    [ChatScope(ChatScope.STARTUP, CanWrite = false)]
    [Team(Team.STARTUP)]
    public class StartupFounder : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new RecruiterAbility(this, targets[0]);
        }
    }
}