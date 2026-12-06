using GameLogic.Attributes;
using GameLogic.ClassicMafia.Attributes;

namespace GameLogic.ClassicMafia.Roles
{
    /// <summary>
    /// Recruit role. Temporarily belongs to <see cref="Team.TOWN">Town</see>.
    /// No abilities. Recruits into <see cref="Mafia">Mafiosi</see>.
    /// </summary>
    [Executor(ExecutorType.NONE)]
    [Category(RoleCategory.GOVERMENT)]
    [Team(Team.TOWN)]
    public class Recruit : Role
    {

    }
}