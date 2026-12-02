using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Political Strategist role. Independent and belongs to <see cref="Team.SINGLES">None</see>.
    /// Every overtime, can make someone perform their role action on a target
    /// of her choosing, even if they missed a turn.
    /// </summary>
    [Executor(ExecutorType.TARGET_ANYTARGET)]
    [Team(Team.SINGLES)]
    public class PoliticalStrategist : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new ControlAbility(this, targets[0], targets[1]);
        }
    }
}