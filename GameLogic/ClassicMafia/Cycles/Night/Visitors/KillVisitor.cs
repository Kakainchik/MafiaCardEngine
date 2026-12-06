using GameLogic.ClassicMafia.Roles;
using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Cycles.Night.Visitors
{
    public class KillVisitor : BaseVisitor
    {
        public KillVisitor(IExecutor executor) : base(executor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            if(target is Godfather)
            {
                //Godfather cannot get killed at the night
                Success = false;
            }
            else
            {
                target.IsAlive = false;
                target.Owner?.SetDeathReason(Visitor);
                Success = true;
            }

            return new ActionLog
            {
                Action = ActionType.KILL,
                Executor = Visitor,
                Target = target,
                Success = Success
            };
        }
    }
}