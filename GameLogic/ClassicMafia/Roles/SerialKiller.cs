using GameLogic.Attributes;
using GameLogic.ClassicMafia.Attributes;
using GameLogic.ClassicMafia.Cycles.Night.Abilities;
using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Roles
{
    /// <summary>
    /// Serial killer role. Independent and belongs to <see cref="Team.SERIAL_KILLER">None</see>.
    /// Can kill anyone every night.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [Category(RoleCategory.KILLING)]
    [Team(Team.SERIAL_KILLER)]
    public class SerialKiller : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new SerialKillerAbility(this, targets[0]);
        }
    }
}