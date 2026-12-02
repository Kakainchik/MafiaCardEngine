using GameLogic.Attributes;
using GameLogic.ParanoiaCorp.Attributes;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// General Director role. Belongs to <see cref="Team.CORPORATION">Corporation</see>.
    /// Cannot be targeted. Has no overtime authority. Makes sole decisions on dismissals during the day.
    /// A mandatory, unique, open role.
    /// </summary>
    [Unique]
    [Executor(ExecutorType.NONE)]
    [Team(Team.CORPORATION)]
    public class GeneralDirector : Role
    {
        public int VetoCount { get; set; } = 2;
    }
}