using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Cycles.Night.Visitors
{
    public class InvestigateVisitor : BaseVisitor
    {
        public InvestigateVisitor(IExecutor visitor) : base(visitor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            //No restrictions
            Success = true;
            return new ActionLog
            {
                Action = ActionType.INVESTIGATE,
                Executor = Visitor,
                Target = target,
                Success = Success
            };
        }
    }
}