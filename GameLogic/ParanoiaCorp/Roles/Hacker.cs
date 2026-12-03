using GameLogic.Attributes;
using GameLogic.Interfaces;
using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Model.Abilities;

namespace GameLogic.ParanoiaCorp.Roles
{
    /// <summary>
    /// Role of a hacker. Belongs to <see cref="Team.SYNDICATE">Syndicate</see>.
    /// Can block another person's actions every overtime.
    /// </summary>
    [Executor(ExecutorType.TARGET)]
    [ChatScope(ChatScope.SYNDICATE, CanWrite = true)]
    [Team(Team.SYNDICATE)]
    public class Hacker : Role, IExecutor
    {
        public bool DidActionPreviousTurn { get; set; }
        public ITarget? PreviousTarget { get; set; }

        public IAbility GetAbility(int selectAbility, params ITarget[] targets)
        {
            if(PreviousTarget is not null && targets[0] == PreviousTarget)
            {
                // In case of someone forced to use the ability
                // but the hacker is on cooldown
                return new IdleAbility(this);
            }
            else
            {
                return new BlockAbility(this, targets[0]);
            }
        }
    }
}