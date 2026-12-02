using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Raider role. Independent and belongs to <see cref="Team.SINGLES">None</see>.
    /// During overtime, either block or dismiss the target. The result is determined randomly.
    /// The result of the action is determined randomly.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [Team(Team.SINGLES)]
    public class Raider : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            int r = Random.Shared.Next(2);
            if(r == 0)
            {
                return new BlockAbility(this, targets[0]);
            }
            else
            {
                return new FireAbility(this, targets[0]);
            }
        }
    }
}