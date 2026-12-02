namespace WebServer.Shared.Common.Model
{
    public record class UserProfileDTO
    {
        public required long Id { get; init; }
        public required string Username { get; init; }
        public required string Nickname { get; init; }
    }
}