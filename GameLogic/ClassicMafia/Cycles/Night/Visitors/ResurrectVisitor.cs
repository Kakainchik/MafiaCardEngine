using GameLogic.ClassicMafia.Attributes;
using GameLogic.ClassicMafia.Extensions;
using GameLogic.ClassicMafia.Roles;
using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Cycles.Night.Visitors
{
    public class ResurrectVisitor : BaseVisitor
    {
        public ResurrectVisitor(ITarget visitor) : base(visitor)
        {

        }

        public override ActionLog VisitTarget(ITarget target)
        {
            if(target.IsAlive)
            {
                //Cannot ressurect alive target
                Success = false;
            }
            else if(target.GetTeam() == Team.UNDEAD)
            {
                //Cannot ressurect undead
                Success = false;
            }
            else
            {
                target.Owner?.ChangeRole(new Zombie());
                target.Owner?.SetDeathReason(null);
                Success = true;
            }

            return new ActionLog
            {
                Action = ActionType.RESSURECT,
                Executor = Visitor,
                Target = target,
                Success = Success
            };
        }
    }
}