namespace WebServer.Shared.Model
{
    public record class AggregateValidationDTO
    {
        public required bool IsValid { get; init; }
        public required IEnumerable<string> Errors { get; init; }
    }

    public record class UserRoomDisplayDTO
    {
        public required long Id { get; init; }
        public required string Nickname { get; init; }
        public required bool IsReady { get; init; }
        public required bool IsConnected { get; init; }
    }

    public record class JoinRoomDTO
    {
        public required int RoomId { get; init; }
        public required GameSignature Game { get; init; }
        public required IEnumerable<UserRoomDisplayDTO> Users { get; init; }
        public required string HubUrl { get; init; }
    }
}