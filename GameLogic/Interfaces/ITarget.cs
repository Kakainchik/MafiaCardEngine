namespace GameLogic.Interfaces
{
    public interface ITarget
    {
        bool IsAlive { get; set; }
        bool HasLeftHouse { get; set; }
        IRoleOwner? Owner { get; set; }
        ICollection<IVisitor> Visitors { get; }

        IEnumerable<ActionLog> AcceptVisitors();
    }
}