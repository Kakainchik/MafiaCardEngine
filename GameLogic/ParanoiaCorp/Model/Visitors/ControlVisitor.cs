using GameLogic.Interfaces;

namespace GameLogic.ParanoiaCorp.Model.Visitors
{
    public class ControlVisitor : BaseVisitor
    {
        public ControlVisitor(IExecutor visitor) : base(visitor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            //No restrinction for a controling role
            Success = true;
            return new ActionLog
            {
                Action = ActionType.CONTROL,
                Executor = this.Visitor,
                Target = target,
                Success = this.Success
            };
        }
    }
}