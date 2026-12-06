using GameLogic.Attributes;
using GameLogic.ClassicMafia.Roles;
using GameLogic.Extensions;
using GameLogic.Interfaces;

namespace GameLogic.ClassicMafia.Cycles.Night.Abilities
{
    [AbilityPriority(APriority.B1)]
    public class GodfatherOrderAbility : IAbility
    {
        private readonly OrderTarget orderTarget;

        public ITarget[] Targets { get; }
        public IExecutor Holder { get; }

        public GodfatherOrderAbility(IExecutor holder, ITarget target, OrderTarget order)
        {
            Holder = holder;
            Targets = new[] { target };
            orderTarget = order;
        }

        public void Condition(ref List<IAbility> order, IEnumerable<Role> aliveRoles)
        {
            switch(orderTarget)
            {
                case OrderTarget.MAFIA:
                {
                    IEnumerable<MafiaAbility> mafiaAbilities = order.OfType<MafiaAbility>();

                    //Change target for current abilities
                    foreach(MafiaAbility m in mafiaAbilities)
                    {
                        m.Targets[0] = Targets[0];
                    }

                    //Create the action for other mafiosi
                    IEnumerable<Mafia> holders = mafiaAbilities.Select(a => a.Holder)
                        .Cast<Mafia>();
                    IEnumerable<Mafia> mafiaRoles = aliveRoles.OfType<Mafia>();
                    mafiaRoles = mafiaRoles.Except(holders);
                    foreach(Mafia role in mafiaRoles)
                    {
                        order.PutByPriority(role.GetAbility(1, Targets[0]));
                    }
                    break;
                }
                case OrderTarget.COUNSELOR:
                {
                    IEnumerable<InvestigateAbility> counselorAbilities = order.OfType<InvestigateAbility>();

                    //Change target for current abilities
                    foreach(InvestigateAbility m in counselorAbilities)
                    {
                        m.Targets[0] = Targets[0];
                    }

                    //Create the action for other counselors
                    IEnumerable<Counselor> holders = counselorAbilities.Select(a => a.Holder)
                        .Cast<Counselor>();
                    IEnumerable<Counselor> counselorRoles = aliveRoles.OfType<Counselor>();
                    counselorRoles = counselorRoles.Except(holders);
                    foreach(Counselor role in counselorRoles)
                    {
                        order.PutByPriority(role.GetAbility(1, Targets[0]));
                    }
                    break;
                }
            }
        }

        public void SendVisitor()
        {
            //No visitor needed to send
            //Stay at home
            Holder.HasLeftHouse = false;
        }

        public enum OrderTarget
        {
            MAFIA,
            COUNSELOR
        }
    }
}