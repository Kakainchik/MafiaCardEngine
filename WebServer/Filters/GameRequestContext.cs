namespace WebServer.Filters
{
    public interface IGameRequestContext
    {
        int? RoomId { get; }
        long UserId { get; }
    }

    public class GameRequestContext : IGameRequestContext
    {
        public int? RoomId { get; set; }
        public long UserId { get; set; }
    }
}
