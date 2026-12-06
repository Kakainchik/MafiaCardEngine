using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Model.Visitors;

namespace GameLogic.ParanoiaCorp.Model.Abilities
{
    [AbilityPriority(APriority.B128)]
    public class PingAbility : IAbility
    {
        public PingType Ping { get; }
        public ITarget[] Targets { get; }
        public IExecutor Holder { get; }

        public PingAbility(IExecutor holder, ITarget target, PingType ping)
        {
            Holder = holder;
            Targets = new[] { target };
            Ping = ping;
        }

        public void Condition(ref List<IAbility> order, IEnumerable<Role> aliveRoles)
        {
            // No pre-condition
        }

        public void SendVisitor()
        {
            PingVisitor visitor = new PingVisitor(Holder, Ping);
            Targets[0].Visitors.Add(visitor);
            Holder.HasLeftHouse = true;
        }
    }
}