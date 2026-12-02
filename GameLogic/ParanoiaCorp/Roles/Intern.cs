using GameLogic.Attributes;
using GameLogic.ParanoiaCorp.Attributes;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Intern role. Belongs to <see cref="Team.CORPORATION">Corporation</see>.
    /// No abilities. Recruits into <see cref="MasterOfCompromising">Master of Compromising</see>.
    /// </summary>
    [Executor(ExecutorType.NONE)]
    [Team(Team.CORPORATION)]
    public class Intern : Role
    {

    }
}