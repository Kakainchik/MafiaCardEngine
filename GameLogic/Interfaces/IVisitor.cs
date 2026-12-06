namespace GameLogic.Interfaces
{
    public interface IVisitor
    {
        ITarget Visitor { get; }
        bool Success { get; }

        ActionLog VisitTarget(ITarget target);
    }
}