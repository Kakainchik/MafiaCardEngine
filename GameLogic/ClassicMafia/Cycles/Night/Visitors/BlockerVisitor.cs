using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.ClassicMafia.Cycles.Night.Visitors
{
    public class BlockerVisitor : BaseVisitor
    {
        public BlockerVisitor(IExecutor visitor) : base(visitor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            // No restriction
            Success = true;

            if(Visitor is Hacker hacker)
            {
                hacker.PreviousTarget = target;
                hacker.DidActionPreviousTurn = true;
            }

            return new ActionLog
            {
                Action = ActionType.BLOCK,
                Executor = Visitor,
                Target = target,
                Success = Success
            };
        }
    }
}