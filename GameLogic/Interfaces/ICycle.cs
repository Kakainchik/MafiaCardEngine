namespace GameLogic.Interfaces
{
    public interface ICycle
    {
        bool CanFinish();
        ICycle NextCycle();
    }
}