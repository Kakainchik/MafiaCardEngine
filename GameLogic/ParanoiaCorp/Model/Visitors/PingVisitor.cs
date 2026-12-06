using GameLogic.Interfaces;

namespace GameLogic.ParanoiaCorp.Model.Visitors
{
    public class PingVisitor : BaseVisitor
    {
        private PingType ping;

        public PingVisitor(IExecutor executor, PingType ping) : base(executor)
        {
            this.ping = ping;
        }

        public override ActionLog VisitTarget(ITarget target)
        {
            base.Success = true;
            return new ActionLog
            {
                Action = ActionType.PING,
                Executor = this.Visitor,
                Target = target,
                Success = this.Success,
                Parameter = ping
            };
        }
    }
}