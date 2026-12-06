using GameLogic.Interfaces;

namespace GameLogic.ParanoiaCorp.Model.Visitors
{
    public class SwapVisitor : BaseVisitor
    {
        public SwapVisitor(IExecutor visitor) : base(visitor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            //No restrictions
            Success = true;
            return new ActionLog
            {
                Action = ActionType.SWAP,
                Executor = this.Visitor,
                Target = target,
                Success = this.Success
            };
        }
    }
}