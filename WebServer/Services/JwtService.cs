using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using WebServer.Model.User;
using WebServer.Shared.Common.Model;

namespace WebServer.Services
{
    public interface IJwtService
    {
        string GenerateJwtToken(long userId, bool isAdmin = false, bool isGuest = false);
        Task<RefreshTokenDTO> GenerateRefreshToken();
        long? ValidateJwtToken(string token);
    }

    public class JwtService : IJwtService
    {
        private readonly JwtSettings jwtSettings;
        private readonly ITokenRepository tokenRepository;

        public JwtService(IOptions<JwtSettings> jwtSettings, ITokenRepository tokenRepository)
        {
            this.jwtSettings = jwtSettings.Value;
            this.tokenRepository = tokenRepository;
        }

        /// <summary>
        /// Gets random token sized 40 bytes.
        /// </summary>
        /// <returns>Token string.</returns>
        public string GenerateJwtToken(long userId, bool isAdmin = false, bool isGuest = false)
        {
            // Generate token that is valid for 20 day
            byte[] key = Encoding.ASCII.GetBytes(jwtSettings.Secret);
            JwtSecurityTokenHandler tokenHandler = new JwtSecurityTokenHandler();
            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString(), ClaimValueTypes.Integer64)
            };

            if(isAdmin)
            {
                claims.Add(new Claim(ClaimTypes.Role, "Admin", ClaimValueTypes.String));
            }

            DateTime expires;
            if(isGuest)
            {
                claims.Add(new Claim(ClaimTypes.Role, "Guest", ClaimValueTypes.String));
                expires = DateTime.UtcNow.AddHours(6);
            }
            else
            {
                expires = DateTime.UtcNow.AddDays(20);
            }

            SecurityTokenDescriptor tokenDescriptor = new SecurityTokenDescriptor()
            {
                Subject = new ClaimsIdentity(claims),
                Expires = expires,
                Audience = jwtSettings.Audience,
                Issuer = jwtSettings.Issuer,
                SigningCredentials = new SigningCredentials(
                        new SymmetricSecurityKey(key),
                        SecurityAlgorithms.HmacSha256Signature)
            };
            SecurityToken token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public async Task<RefreshTokenDTO> GenerateRefreshToken()
        {
            async Task<string> GetUniqueToken()
            {
                string token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
                bool isExist = await tokenRepository.IsTokenExist(token);

                if(isExist)
                {
                    return await GetUniqueToken();
                }
                else
                {
                    return token;
                }
            }

            string newToken = await GetUniqueToken();
            RefreshTokenDTO entity = new RefreshTokenDTO
            {
                RefreshToken = newToken,
                Created = DateTime.UtcNow,
                Experies = DateTime.UtcNow.AddMonths(4)
            };

            return entity;
        }

        public long? ValidateJwtToken(string token)
        {
            byte[] key = Encoding.ASCII.GetBytes(token);
            JwtSecurityTokenHandler tokenHandler = new JwtSecurityTokenHandler();

            try
            {
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                JwtSecurityToken jwtToken = (JwtSecurityToken)validatedToken;
                long userId = long.Parse(jwtToken.Claims.First(x => x.Type == "Id").Value);

                return userId;
            }
            catch
            {
                return null;
            }
        }
    }
}