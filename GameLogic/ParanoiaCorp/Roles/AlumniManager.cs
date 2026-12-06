using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model;
using GameLogic.ParanoiaCorp.Model.Abilities;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// The role of an Alumni Manager. Belongs to <see cref="Team.OUTSOURCE">Outsource</see>.
    /// At overtime, can speak to the fired employees.
    /// Is Unique.
    /// </summary>
    [Unique]
    [Executor(ExecutorType.TARGET, NumberAbilities = 4)]
    [ChatScope(ChatScope.OUTSOURCE, CanWrite = true)]
    [ChatScope(ChatScope.FIRED, CanWrite = true)]
    [Team(Team.OUTSOURCE)]
    public class AlumniManager : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            PingType ping = (PingType)selectAbility;
            return new PingAbility(this, targets[0], ping);
        }
    }
}