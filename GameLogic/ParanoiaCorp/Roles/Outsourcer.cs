using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// The role of an Outsourcer. Belongs to <see cref="Team.OUTSOURCE">Outsource</see>.
    /// Every overtime decides who to offer an outcource contract.
    /// If the selected target got a compromtation the same shift, they become an <see cref="Outsourcer">Outsourcer</see>.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [ChatScope(ChatScope.OUTSOURCE, CanWrite = true)]
    [Team(Team.OUTSOURCE)]
    public class Outsourcer : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new ResurrectAbility(this, targets[0]);
        }
    }
}