using WebServer.Model.User;

namespace WebServer.Services
{
    public interface IJwtService
    {
        string GenerateJwtToken(ulong userId, string Username, bool isAdmin = false);
        Task<RefreshTokenDTO> GenerateRefreshToken();
        int? ValidateJwtToken(string token);
    }
}