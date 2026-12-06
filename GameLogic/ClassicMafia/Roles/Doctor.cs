using GameLogic.Attributes;
using GameLogic.ClassicMafia.Attributes;
using GameLogic.ClassicMafia.Cycles.Night.Abilities;
using GameLogic.Interfaces;
namespace GameLogic.ClassicMafia.Roles
{
    /// <summary>
    /// Role of the Doctor. Belongs to <see cref="Team.TOWN">Town</see>.
    /// Each night can protect one person from death during that night.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [Category(RoleCategory.SUPPORT)]
    [Team(Team.TOWN)]
    public class Doctor : Role, IExecutor
    {
        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            return new DoctorAbility(this, targets[0]);
        }
    }
}