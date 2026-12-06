using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ClassicMafia.Cycles.Night.Abilities;
using GameLogic.ParanoiaCorp.Attributes;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// The role of a spy. Belongs to <see cref="Team.SYNDICATE">Syndicate</see>.
    /// Each overtime can study one person, as a result of which he can learn their role at the end of the overtime.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [ChatScope(ChatScope.SYNDICATE, CanWrite = true)]
    [Team(Team.SYNDICATE)]
    public class Spy : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new InvestigateAbility(this, targets[0]);
        }
    }
}