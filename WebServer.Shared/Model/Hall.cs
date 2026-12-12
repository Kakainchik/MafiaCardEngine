namespace WebServer.Shared.Model
{
    public record class HostRoomDisplayDTO
    {
        public required long Id { get; init; }
        public required string Nickname { get; init; }
    }

    public record class HallRoomDTO
    {
        public required int Id { get; init; }
        public required bool AllowJoin { get; init; }
        public required HostRoomDisplayDTO Host { get; init; }
        public GameSignature Game { get; init; }
        public required string Title { get; init; }
        public required string? Description { get; init; }
        public required int MaxSeats { get; init; }
        public required int Fullness { get; init; }

        public bool IsFull => Fullness >= MaxSeats;
    }
}