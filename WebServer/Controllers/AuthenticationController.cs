using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using WebServer.Helpers;
using WebServer.Model.User;
using WebServer.Resources;
using WebServer.Services;
using WebServer.Shared.Contracts;
using WebServer.Shared.Model;

namespace WebServer.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthenticationController : ControllerBase
    {
        private const int ADMIN_MAX_FAILS = 5;
        private const int INVITE_MAX_FAILS = 10;
        private const string REFRESH_TOKEN_COOKIE = "RefreshToken";

        private static readonly TimeSpan adminLockWindow = TimeSpan.FromMinutes(15);
        private static readonly Regex usernameRegex = new(@"^[a-zA-Z0-9_]{3,16}$", RegexOptions.Compiled);
        // Simple in-memory brute-force protection for the admin login (per client IP).
        private static readonly ConcurrentDictionary<string, FailAttempt> adminFails = new();
        // Brute-force protection for the 5-digit invite code(per client IP).
        private static readonly ConcurrentDictionary<string, FailAttempt> inviteFails = new();

        private readonly IUserService userService;
        private readonly ITokenService tokenService;
        private readonly IJwtService jwtService;
        private readonly AdminSettings adminSettings;

        public AuthenticationController(IUserService userService,
            ITokenService tokenService,
            IJwtService jwtService,
            IOptions<AdminSettings> adminSettings)
        {
            this.userService = userService;
            this.tokenService = tokenService;
            this.jwtService = jwtService;
            this.adminSettings = adminSettings.Value;
        }
        private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));

        [Authorize]
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers([FromQuery] int page = 1)
        {
            IEnumerable<UserProfileDTO> users = await userService.GetUsers(page);
            return Ok(users);
        }

        [HttpPost("sign-up")]
        public async Task<IActionResult> SignUp([FromBody] SignUpRequest request)
        {
            if(!usernameRegex.IsMatch(request.Username))
            {
                return BadRequest(ServerErrors.InvalidUsername);
            }

            string ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            DateTime now = DateTime.UtcNow;

            if(inviteFails.ContainsKey(ip))
            {
                FailAttempt attempt = inviteFails[ip];
                if(now - attempt.Since < adminLockWindow
                    && attempt.Fails >= INVITE_MAX_FAILS)
                {
                    return StatusCode(StatusCodes.Status429TooManyRequests,
                        string.Format(ServerErrors.InviteRateLimit, adminLockWindow.Minutes));
                }
            }

            if(string.IsNullOrWhiteSpace(adminSettings.InviteCode))
            {
                // Server should not fail but inform the invite code is not configured
                return StatusCode(StatusCodes.Status503ServiceUnavailable, ServerErrors.RegistrationUnavailable);
            }

            byte[] given = Encoding.UTF8.GetBytes(request.InviteCode.Trim());
            byte[] want = Encoding.UTF8.GetBytes(adminSettings.InviteCode.Trim());
            if(given.Length == want.Length && CryptographicOperations.FixedTimeEquals(given, want))
            {
                inviteFails.TryRemove(ip, out _);
            }
            else
            {
                inviteFails.AddOrUpdate(ip,
                    _ => new FailAttempt(1, now),
                    (_, old) => now - old.Since < adminLockWindow
                        ? new FailAttempt(old.Fails + 1, old.Since)
                        : new FailAttempt(1, now));

                await Task.Delay(500);

                return BadRequest(ServerErrors.InvalidInviteCode);
            }

            Result result = await userService.CreateUser(request.Username.Trim(),
                request.Password,
                request.Nickname);
            
            return result.IsSuccess ? Ok() : this.MapError(result.Error);
        }

        [HttpPost("sign-in")]
        public async Task<IActionResult> SignIn([FromBody] SignInRequest request)
        {
            if(!usernameRegex.IsMatch(request.Username))
            {
                return BadRequest(ServerErrors.InvalidUsername);
            }

            if(request.Username == adminSettings.Username)
            {
                return BadRequest(ServerErrors.InvalidCredentials);
            }

            Result<JwtDTO> jwtResult = await tokenService.Authenticate(request.Username, request.Password);
            if(!jwtResult.IsSuccess)
            {
                return this.MapError(jwtResult.Error);
            }

            AuthenticationDTO response = new AuthenticationDTO
            {
                Id = jwtResult.Value!.Id,
                Username = jwtResult.Value!.Username,
                JwtToken = jwtResult.Value!.JwtToken,
                RefreshToken = jwtResult.Value!.RefreshToken
            };
            SetTokenCookie(response.RefreshToken);

            return Ok(response);
        }

        [HttpPost("guest-sign-in")]
        public async Task<IActionResult> GuestSignIn([FromBody] GuestSignInRequest request)
        {
            if(!usernameRegex.IsMatch(request.Username))
            {
                return BadRequest(ServerErrors.InvalidUsername);
            }

            if(request.Username == adminSettings.Username)
            {
                return Conflict(ServerErrors.UsernameAlreadyUsed);
            }

            bool userExist = await userService.IsGuestExist(request.Username);
            if(userExist)
            {
                return Conflict(ServerErrors.UsernameAlreadyUsed);
            }

            Result<GuestDTO> guestResult = userService.AddGuest(request.Username);
            if(!guestResult.IsSuccess)
            {
                return this.MapError(guestResult.Error);
            }

            guestResult.Value!.JwtToken = jwtService.GenerateJwtToken(guestResult.Value.Id, isGuest: true);
            
            return Ok(guestResult.Value);
        }

        [HttpPost("admin-sign-in")]
        public async Task<IActionResult> AdminSignIn([FromBody] SignInRequest request)
        {
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            DateTime now = DateTime.UtcNow;

            if(adminFails.TryGetValue(ip, out FailAttempt state)
                && now - state.Since < adminLockWindow
                && state.Fails >= ADMIN_MAX_FAILS)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests,
                        string.Format(ServerErrors.InviteRateLimit, adminLockWindow.Minutes));
            }

            bool loginOk = CryptographicOperations.FixedTimeEquals(Hash(request.Username), Hash(adminSettings.Username));
            bool passOk = CryptographicOperations.FixedTimeEquals(Hash(request.Password), Hash(adminSettings.Password));

            if(!(loginOk && passOk))
            {
                adminFails.AddOrUpdate(ip,
                    _ => new FailAttempt(1, now),
                    (_, old) => now - old.Since < adminLockWindow
                        ? new FailAttempt(old.Fails + 1, old.Since)
                        : new FailAttempt(1, now));

                await Task.Delay(500);
                return BadRequest(ServerErrors.InvalidCredentials);
            }

            adminFails.TryRemove(ip, out _);

            // The admin is a regular DB user; create it on first login.
            if(!await userService.IsUserExist(adminSettings.Username))
            {
                Result createResult = await userService.CreateUser(adminSettings.Username,
                    adminSettings.Password,
                    null);
                if(!createResult.IsSuccess)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, ServerErrors.AdminCreateFailed);
                }
            }

            Result<JwtDTO> jwtResult = await tokenService.Authenticate(adminSettings.Username,
                adminSettings.Password,
                isAdmin: true);
            if(!jwtResult.IsSuccess)
            {
                return this.MapError(jwtResult.Error);
            }

            AuthenticationDTO response = new AuthenticationDTO
            {
                Id = jwtResult.Value!.Id,
                Username = jwtResult.Value!.Username,
                JwtToken = jwtResult.Value!.JwtToken,
                RefreshToken = jwtResult.Value!.RefreshToken
            };
            SetTokenCookie(response.RefreshToken);

            return Ok(response);
        }

        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromQuery] string? tkn)
        {
            string? token = Request.Cookies[REFRESH_TOKEN_COOKIE] ?? tkn;
            if(string.IsNullOrEmpty(token))
            {
                return Unauthorized(ServerErrors.InvalidRefreshToken);
            }

            Result<JwtDTO> jwtResult = await tokenService.RefreshToken(token);
            if(!jwtResult.IsSuccess)
            {
                return this.MapError(jwtResult.Error);
            }

            AuthenticationDTO response = new AuthenticationDTO
            {
                Id = jwtResult.Value!.Id,
                Username = jwtResult.Value!.Username,
                JwtToken = jwtResult.Value!.JwtToken,
                RefreshToken = jwtResult.Value!.RefreshToken
            };
            SetTokenCookie(response.RefreshToken);

            return Ok(response);
        }

        [HttpPost("revoke-token")]
        public async Task<IActionResult> RevokeToken()
        {
            // Accept refresh token in cookie
            string? token = Request.Cookies[REFRESH_TOKEN_COOKIE];

            if(string.IsNullOrEmpty(token))
            {
                return BadRequest();
            }

            await tokenService.RevokeToken(token);
            return Ok();
        }

        private void SetTokenCookie(string token)
        {
            CookieOptions cookieOptions = new CookieOptions()
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddDays(7)
            };
            Response.Cookies.Append(REFRESH_TOKEN_COOKIE, token, cookieOptions);
        }

        private struct FailAttempt
        {
            internal int Fails;
            internal DateTime Since;

            internal FailAttempt(int fails, DateTime since)
            {
                Fails = fails;
                Since = since;
            }
        }
    }
}