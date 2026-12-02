using GameLogic.Attributes;
using GameLogic.ClassicMafia.Attributes;

namespace GameLogic.ClassicMafia.Roles
{
    /// <summary>
    /// Role of a townsman. Belongs to <see cref="Team.TOWN">Town</see>.
    /// No abilities.
    /// </summary>
    [Executor(ExecutorType.NONE)]
    [Category(RoleCategory.GOVERMENT)]
    [Team(Team.TOWN)]
    public class Citizen : Role
    {

    }
}