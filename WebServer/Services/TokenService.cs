using WebServer.Helpers;
using WebServer.Model.User;
using WebServer.Resources;
using WebServer.Shared.Model;

namespace WebServer.Services
{
    public interface ITokenService
    {
        Task<Result<JwtDTO>> Authenticate(string username, string password, bool isAdmin = false);
        Task<Result<JwtDTO>> RefreshToken(string token);
        Task<Result> RevokeToken(string token);
    }

    public class TokenService : ITokenService
    {
        private readonly IJwtService jwtService;
        private readonly IUserRepository userRepository;
        private readonly ITokenRepository tokenRepository;

        public TokenService(IJwtService jwtService, IUserRepository userRepository, ITokenRepository tokenRepository)
        {
            this.jwtService = jwtService;
            this.userRepository = userRepository;
            this.tokenRepository = tokenRepository;
        }

        public async Task<Result<JwtDTO>> Authenticate(string username, string password, bool isAdmin = false)
        {
            UserEntity? user = await userRepository.GetUser(username);

            if(user is null || !PasswordHasher.ValidatePassword(password, user.Hash))
            {
                return new Error(ErrorType.VALIDATION, ServerErrors.InvalidCredentials);
            }

            RefreshTokenDTO refreshToken = await jwtService.GenerateRefreshToken();

            RefreshTokenEntity tokenEntity = new RefreshTokenEntity
            {
                Token = refreshToken.RefreshToken,
                Created = refreshToken.Created,
                Experies = refreshToken.Experies
            };

            await tokenRepository.AttachTokenToUser(user.Id, tokenEntity);
            await tokenRepository.RemoveUserOldTokens(user.Id);

            return new JwtDTO
            {
                Id = user.Id,
                Username = user.Username,
                JwtToken = jwtService.GenerateJwtToken(user.Id, isAdmin: isAdmin),
                RefreshToken = tokenEntity.Token
            };
        }

        public async Task<Result<JwtDTO>> RefreshToken(string token)
        {
            UserEntity? user = await userRepository.GetUserByRefreshToken(token);
            if(user is null)
            {
                return Errors.InvalidRefreshToken();
            }

            RefreshTokenEntity refreshToken = user.RefreshTokens.Single(t => t.Token == token);

            if(refreshToken.IsRevoked)
            {
                RevokeDescendantRefreshTokens(refreshToken,
                    user,
                    "Attempted reuse of revoked ancestor token");
                await userRepository.UpdateUser(user);
            }

            if(refreshToken.IsExpired)
            {
                return Errors.InvalidRefreshToken();
            }

            // Replace old token with a new one
            RefreshTokenEntity newRefreshToken = await RotateRefreshToken(refreshToken);
            user.RefreshTokens.Add(newRefreshToken);

            await userRepository.UpdateUser(user);

            // Remove old refresh tokens
            await tokenRepository.RemoveUserOldTokens(user.Id);

            return new JwtDTO
            {
                Id = user.Id,
                Username = user.Username,
                JwtToken = jwtService.GenerateJwtToken(user.Id),
                RefreshToken = newRefreshToken.Token
            };
        }

        public async Task<Result> RevokeToken(string token)
        {
            UserEntity? user = await userRepository.GetUserByRefreshToken(token);
            if(user is null)
            {
                return Errors.InvalidRefreshToken();
            }

            RefreshTokenEntity refreshToken = user.RefreshTokens.Single(x => x.Token == token);

            if(!refreshToken.IsActive)
            {
                return Errors.InvalidRefreshToken();
            }

            // Revoke token and save
            RevokeRefreshToken(refreshToken, "Revoked without replacement");
            
            await userRepository.UpdateUser(user);

            return Result.Success();
        }

        private void RevokeDescendantRefreshTokens(RefreshTokenEntity refreshToken, UserEntity user, string reason)
        {
            // Recursively traverse the refresh token chain and ensure all descendants are revoked
            if(!string.IsNullOrEmpty(refreshToken.ReplacedByToken))
            {
                RefreshTokenEntity? childToken = user.RefreshTokens.SingleOrDefault(
                    x => x.Token == refreshToken.ReplacedByToken);

                if(childToken is null)
                        return;

                if(childToken.IsActive)
                {
                    RevokeRefreshToken(childToken, reason);
                }
                else
                {
                    RevokeDescendantRefreshTokens(childToken, user, reason);
                }
            }
        }

        private void RevokeRefreshToken(RefreshTokenEntity token,
            string? reason = null,
            string? replacedByToken = null)
        {
            token.Revoked = DateTime.UtcNow;
            token.ReasonRevoked = reason;
            token.ReplacedByToken = replacedByToken;
        }

        private async Task<RefreshTokenEntity> RotateRefreshToken(RefreshTokenEntity token)
        {
            RefreshTokenDTO tokenDTO = await jwtService.GenerateRefreshToken();
            RefreshTokenEntity newRefreshToken = new RefreshTokenEntity()
            {
                 Token = tokenDTO.RefreshToken,
                 Created = tokenDTO.Created,
                 Experies = tokenDTO.Experies
            };
            RevokeRefreshToken(newRefreshToken,
                "Replaced by new token",
                newRefreshToken.Token);

            return newRefreshToken;
        }
    }
}