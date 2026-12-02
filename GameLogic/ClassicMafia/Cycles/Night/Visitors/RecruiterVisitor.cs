using GameLogic.ClassicMafia.Roles;
using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Cycles.Night.Visitors
{
    public class RecruiterVisitor : BaseVisitor
    {
        public RecruiterVisitor(IExecutor visitor) : base(visitor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            switch(Visitor)
            {
                case Godfather:
                {
                    GodfatherRecruit(target);
                    break;
                }
                case CultusLeader:
                {
                    CultusRecruit(target);
                    break;
                }
            }

            return new ActionLog
            {
                Action = ActionType.RECRUIT,
                Executor = Visitor,
                Target = target,
                Success = Success
            };
        }

        private void GodfatherRecruit(ITarget target)
        {
            if(target is Recruit)
            {
                if(target.IsAlive)
                {
                    target.Owner?.ChangeRole(new Recruit());
                }
                Success = true;
            }
            else if(target is Prostitute)
            {
                if(target.IsAlive)
                {
                    target.Owner?.ChangeRole(new Prostitute());
                }
                Success = true;
            }
            else
            {
                Success = false;
            }
        }

        private void CultusRecruit(ITarget target)
        {
            if(target is Cultist
                || target is Godfather
                || target is CultusLeader)
            {
                Success = false;
            }
            else
            {
                if(target.IsAlive)
                {
                    target.Owner?.ChangeRole(new Cultist());
                }
                Success = true;
            }
        }
    }
}