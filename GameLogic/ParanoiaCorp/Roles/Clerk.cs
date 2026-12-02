using GameLogic.Attributes;
using GameLogic.ParanoiaCorp.Attributes;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Role of a clerk. Belongs to <see cref="Team.CORPORATION">Corporation</see>.
    /// No overtime authority.
    /// </summary>
    [Executor(ExecutorType.NONE)]
    [Team(Team.CORPORATION)]
    public class Clerk : Role
    {

    }
}