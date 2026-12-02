using GameLogic.Attributes;
using GameLogic.ParanoiaCorp.Attributes;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Role of a Shareholder. Belongs to <see cref="Team.CORPORATION">Corporation</see>.
    /// Can communicate with other Shareholders at night.
    /// </summary>
    [Executor(ExecutorType.NONE)]
    [ChatScope(ChatScope.SHAREHOLDER, CanWrite = true)]
    [Team(Team.CORPORATION)]
    public class Shareholder : Role
    {

    }
}