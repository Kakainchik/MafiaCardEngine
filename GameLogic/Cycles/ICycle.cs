using GameLogic.ParanoiaCorp;

namespace GameLogic.Cycles
{
    public interface ICycle
    {
        bool CanFinish();
        ICycle NextCycle();
    }

    public abstract class InitialCycle : ICycle
    {
        public GameEngine? Engine { get; internal set; }

        public abstract bool CanFinish();
        public abstract ICycle NextCycle();
    }
}