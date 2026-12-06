using GameLogic.Attributes;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Visitors;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Role of the Layoff Candidate. Temporarily belongs to <see cref="Team.CORPORATION">Corporation</see>.
    /// If got layoffed at overnight, will turn into <see cref="Outsourcer">Outsourcer</see>.
    /// </summary>
    [Executor(ExecutorType.NONE)]
    [Team(Team.CORPORATION)]
    public class LayoffCandidate : Role
    {
        public override IEnumerable<ActionLog> AcceptVisitors()
        {
            foreach(ActionLog l in base.AcceptVisitors())
            {
                yield return l;
            }

            //If got layoffed - turn into Outsourcer
            if(!IsAlive)
            {
                ResurrectVisitor ressurect = new ResurrectVisitor(this);
                yield return ressurect.VisitTarget(this);
            }
        }
    }
}