using Newtonsoft.Json;

namespace WebServer.Controllers.Authentication
{
    public record class AuthenticationResponse
    {
        public ulong Id { get; init; }
        public string Username { get; init; }
        public string JwtToken { get; init; }
        public bool IsAdmin { get; init; }

        [JsonIgnore]
        public string RefreshToken { get; init; }

        public AuthenticationResponse(ulong id, string username, string jwtToken, string refreshToken, bool isAdmin = false)
        {
            Id = id;
            IsAdmin = isAdmin;
            Username = username;
            JwtToken = jwtToken;
            RefreshToken = refreshToken;
        }
    }
}