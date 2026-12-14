namespace WebServer.Model.Room
{
    public record class UserRoomDomain
    {
        public required long Id { get; init; }
        public required string Nickname { get; init; }
        public required bool IsReady { get; init; }
        public bool IsConnected { get; init; }
    }
}