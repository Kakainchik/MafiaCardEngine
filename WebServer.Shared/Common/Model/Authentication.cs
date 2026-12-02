using System.Text.Json.Serialization;

namespace WebServer.Shared.Common.Model
{
    public record class GuestDTO
    {
        public required long Id { get; init; }
        public required string Username { get; init; }
        public string JwtToken { get; set; } = null!;
    }

    public record class JwtDTO
    {
        public required long Id { get; init; }
        public required string Username { get; init; }
        public required string JwtToken { get; init; }
        public required string RefreshToken { get; init; }
    }

    public record class RefreshTokenDTO
    {
        public required string RefreshToken { get; init; }
        public required DateTime Created { get; init; }
        public required DateTime Experies { get; init; }
    }

    public record class AuthenticationDTO
    {
        public required long Id { get; init; }
        public required string Username { get; init; }
        public required string JwtToken { get; init; }

        [JsonIgnore]
        public required string RefreshToken { get; init; }
    }
}