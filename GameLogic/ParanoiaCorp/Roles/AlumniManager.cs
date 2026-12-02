using GameLogic.Attributes;
using GameLogic.ParanoiaCorp.Attributes;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// The role of an Alumni Manager. Belongs to <see cref="Team.OUTSOURCE">Outsource</see>.
    /// At overtime, can speak to the fired employees.
    /// Is Unique.
    /// </summary>
    [Unique]
    [Executor(ExecutorType.NONE)]
    [ChatScope(ChatScope.OUTSOURCE, CanWrite = true)]
    [ChatScope(ChatScope.FIRED, CanWrite = true)]
    [Team(Team.OUTSOURCE)]
    public class AlumniManager : Role
    {

    }
}