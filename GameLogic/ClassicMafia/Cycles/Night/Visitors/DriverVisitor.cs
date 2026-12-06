using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Cycles.Night.Visitors
{
    public class DriverVisitor : BaseVisitor
    {
        public DriverVisitor(IExecutor visitor) : base(visitor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            //No restrictions
            Success = true;
            return new ActionLog
            {
                Action = ActionType.SWAP,
                Executor = Visitor,
                Target = target,
                Success = Success
            };
        }
    }
}