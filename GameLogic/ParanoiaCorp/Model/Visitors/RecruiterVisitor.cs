using GameLogic.Cycles.Night;
using GameLogic.Cycles.Night.Visitors;
using GameLogic.Interfaces;
using GameLogic.Model;
using GameLogic.ParanoiaCorp.Roles;
using GameLogic.Roles;

namespace GameLogic.ParanoiaCorp.Model.Visitors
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
                case ShadowDirector:
                {
                    SyndicateRecruit(target);
                    break;
                }
                case StartupFounder:
                {
                    StartupRecruit(target);
                    break;
                }
            }

            return new ActionLog
            {
                Action = ActionType.RECRUIT,
                Executor = this.Visitor,
                Target = target,
                Success = this.Success
            };
        }

        private void SyndicateRecruit(ITarget target)
        {
            if(target is Intern)
            {
                if(target.IsAlive)
                {
                    target.Owner?.ChangeRole(new MasterOfCompromising());
                }
                Success = true;
            }
            else if(target is SystemAdministrator)
            {
                if(target.IsAlive)
                {
                    target.Owner?.ChangeRole(new Hacker());
                }
                Success = true;
            }
            else
            {
                Success = false;
            }
        }

        private void StartupRecruit(ITarget target)
        {
            if(target is Evangelist
                || target is ShadowDirector
                || target is StartupFounder
                || target is AlumniManager)
            {
                Success = false;
            }
            else
            {
                if(target.IsAlive)
                {
                    target.Owner?.ChangeRole(new Evangelist());
                }
                Success = true;
            }
        }
    }
}