using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Cycles.Night.Visitors
{
    public class WitchVisitor : BaseVisitor
    {
        public WitchVisitor(IExecutor visitor) : base(visitor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            //No restrinction for a witch
            Success = true;
            return new ActionLog
            {
                Action = ActionType.CONTROL,
                Executor = Visitor,
                Target = target,
                Success = Success
            };
        }
    }
}