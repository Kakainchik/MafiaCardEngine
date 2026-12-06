using GameLogic.Interfaces;

namespace GameLogic.ParanoiaCorp.Cycles
{
    public abstract class InitialCycle : ICycle
    {
        public GameEngine? Engine { get; internal set; }

        public abstract bool CanFinish();
        public abstract ICycle NextCycle();
    }
}