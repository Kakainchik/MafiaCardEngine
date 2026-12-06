using GameLogic.Attributes;
using GameLogic.ClassicMafia.Attributes;
using GameLogic.ClassicMafia.Cycles.Night.Abilities;
using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Roles
{
    /// <summary>
    /// Role of a prostitute. Temporarily belongs to <see cref="Team.TOWN">Town</see>.
    /// Can block another person's actions every night.
    /// Recruited as a <see cref="Whore">Whore</see>.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [Category(RoleCategory.SUPPORT)]
    [Team(Team.TOWN)]
    public class Prostitute : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new ProstituteAbility(this, targets[0]);
        }
    }
}