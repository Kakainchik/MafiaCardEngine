using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using WebServer.Helpers;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using WebServer.Model.User;
using WebServer.Services;
using WebServer.Resources;

namespace WebServer.Controllers.Authentication
{
    [Route("api/auth")]
    [ApiController]
    public class AuthenticationController : ControllerBase
    {
        private const string REFRESH_TOKEN_COOKIE = "RefreshToken";

        // Nickname: 3-16 chars, letters(any language), digits, underscore, dash. No spaces/HTML.
        private static readonly Regex NicknameRegex = new(@"^[\p{L}\p{N}_\-]{3,16}$", RegexOptions.Compiled);
        // Simple in-memory brute-force protection for the admin login(per client IP).
        private static readonly ConcurrentDictionary<string,(int Fails, DateTime Since)> AdminFails = new();
        private static readonly TimeSpan AdminLockWindow = TimeSpan.FromMinutes(15);
        private const int ADMIN_MAX_FAILS = 5;

        private readonly IUserService userService;
        private readonly ITokenService tokenService;
        private readonly IJwtService jwtService;
        private readonly IUserRepository userRepository;

        public AuthenticationController(IUserService userService, ITokenService tokenService,
            IJwtService jwtService, IUserRepository userRepository)
        {
            this.userService = userService;
            this.tokenService = tokenService;
            this.jwtService = jwtService;
            this.userRepository = userRepository;
        }

        public class SignUpRequest
        {
            public string? Username { get; set; }
            public string? Password { get; set; }
            public string? InviteCode { get; set; }
            public string? Nickname { get; set; }
        }

        // Brute-force protection for the 5-digit invite code(per client IP).
        private static readonly ConcurrentDictionary<string,(int Fails, DateTime Since)> InviteFails = new();
        private const int INVITE_MAX_FAILS = 10;

        public class AdminLoginRequest
        {
            public string? Login { get; set; }
            public string? Password { get; set; }
        }

        [Authorize]
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers([FromQuery] int page = 1)
        {
            IEnumerable<UserDTO> users = await userService.GetUsers(page);
            return Ok(users);
        }

        [HttpPost("sign_up")]
        public async Task<IActionResult> SignUp([FromBody] SignUpRequest? request)
        {
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            DateTime now = DateTime.UtcNow;

            if(InviteFails.TryGetValue(ip, out var st) && now - st.Since < AdminLockWindow && st.Fails >= INVITE_MAX_FAILS)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests,
                    new { error = ParanoiaMessages.GetCurrent("InviteRateLimit") });
            }

            string? expected = Environment.GetEnvironmentVariable("INVITE_CODE");
            if(string.IsNullOrWhiteSpace(expected))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ParanoiaMessages.GetCurrent("RegistrationClosed") });
            }

            byte[] given = System.Text.Encoding.UTF8.GetBytes((request?.InviteCode ?? string.Empty).Trim());
            byte[] want = System.Text.Encoding.UTF8.GetBytes(expected.Trim());
            if(!(given.Length == want.Length && CryptographicOperations.FixedTimeEquals(given, want)))
            {
                InviteFails.AddOrUpdate(ip,
                    _ =>(1, now),
                   (_, old) => now - old.Since < AdminLockWindow ?(old.Fails + 1, old.Since) :(1, now));
                await Task.Delay(500);
                return BadRequest(new { error = ParanoiaMessages.GetCurrent("InvalidInviteCode") });
            }
            InviteFails.TryRemove(ip, out _);

            if(request is null || !NicknameRegex.IsMatch(request.Username ?? string.Empty))
            {
                return BadRequest(new { error = ParanoiaMessages.GetCurrent("InvalidNickname") });
            }
            if(AdminAuth.IsAdminName(request.Username))
            {
                return Conflict(new { error = ParanoiaMessages.GetCurrent("ReservedNickname") });
            }
            if(string.IsNullOrEmpty(request.Password) || request.Password.Length < 6)
            {
                return BadRequest(new { error = ParanoiaMessages.GetCurrent("PasswordTooShort") });
            }

            bool success = await userService.CreateUser(new CreateUserDTO(request.Username!.Trim(), request.Password!));

            if(success)
            {
                string nick =(request.Nickname ?? string.Empty).Trim();
                if(nick.Length is >= 1 and <= 24 && !nick.Any(char.IsControl) && !AdminAuth.IsAdminName(nick))
                {
                    UserEntity? created = await userRepository.GetUser(request.Username!.Trim());
                    if(created is not null)
                    {
                        created.Nickname = nick;
                        await userRepository.UpdateUser(created);
                    }
                }
            }
            if(success)
            {
                return Ok();
            }
            else
            {
                return BadRequest();
            }
        }

        [HttpPost("sign_in")]
        public async Task<IActionResult> SignIn([FromBody] AuthenticateUserDTO request)
        {
            JwtDTO jwt = await tokenService.Authenticate(request);

            AuthenticationResponse response = new AuthenticationResponse(jwt.Id,
                jwt.Username,
                jwt.JwtToken,
                jwt.RefreshToken);
            SetTokenCookie(response.RefreshToken);

            return Ok(response);
        }

        [HttpPost("guest")]
        public async Task<IActionResult> GuestLogin([FromBody] WebServer.Model.ParanoiaCorp.GuestLoginDTO? dto)
        {
            string name =(dto?.Username ?? string.Empty).Trim();
            if(!NicknameRegex.IsMatch(name))
            {
                return BadRequest(new { error = ParanoiaMessages.GetCurrent("InvalidNickname") });
            }

            if(AdminAuth.IsAdminName(name))
            {
                return Conflict(new { error = ParanoiaMessages.GetCurrent("ReservedNickname") });
            }

            // Random per-account password that nobody knows: the session lives in the browser token only.
            string password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

            bool created = await userService.CreateUser(new CreateUserDTO(name, password));
            if(!created)
            {
                return Conflict(new { error = ParanoiaMessages.GetCurrent("NicknameAlreadyUsed") });
            }

            JwtDTO jwt = await tokenService.Authenticate(new AuthenticateUserDTO(name, password));
            AuthenticationResponse response = new AuthenticationResponse(jwt.Id, jwt.Username, jwt.JwtToken, jwt.RefreshToken);
            SetTokenCookie(response.RefreshToken);
            return Ok(response);
        }

        [HttpPost("admin_login")]
        public async Task<IActionResult> AdminLogin([FromBody] AdminLoginRequest? request)
        {
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            DateTime now = DateTime.UtcNow;

            if(AdminFails.TryGetValue(ip, out var state) && now - state.Since < AdminLockWindow && state.Fails >= ADMIN_MAX_FAILS)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests,
                    new { error = ParanoiaMessages.GetCurrent("InviteRateLimit") });
            }

            if(!AdminAuth.Verify(request?.Login, request?.Password))
            {
                AdminFails.AddOrUpdate(ip,
                    _ =>(1, now),
                   (_, old) => now - old.Since < AdminLockWindow ?(old.Fails + 1, old.Since) :(1, now));
                await Task.Delay(500);
                return BadRequest(new { error = ParanoiaMessages.GetCurrent("AdminCredentialsInvalid") });
            }

            AdminFails.TryRemove(ip, out _);

            // The admin is a regular DB user(needed for room ownership); create it on first login.
            UserEntity? admin = await userRepository.GetUser(AdminAuth.Login);
            if(admin is null)
            {
                string randomPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
                await userService.CreateUser(new CreateUserDTO(AdminAuth.Login, randomPassword));
                admin = await userRepository.GetUser(AdminAuth.Login);
            }
            if(admin is null)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = ParanoiaMessages.GetCurrent("AdminCreateFailed") });
            }

            string hostName = admin.Nickname ?? admin.Username;
            string jwt = jwtService.GenerateJwtToken(admin.Id, hostName, isAdmin: true);
            return Ok(new AuthenticationResponse(admin.Id, hostName, jwt, string.Empty, isAdmin: true));
        }

        [HttpPost("refresh_token")]
        public async Task<IActionResult> RefreshToken([FromQuery] string? tkn)
        {
            var token = Request.Cookies[REFRESH_TOKEN_COOKIE] ?? tkn;
            if(string.IsNullOrEmpty(token))
            {
                return Unauthorized();
            }

            JwtDTO jwt = await tokenService.RefreshToken(token);

            AuthenticationResponse response = new AuthenticationResponse(jwt.Id,
                jwt.Username,
                jwt.JwtToken,
                jwt.RefreshToken);
            SetTokenCookie(response.RefreshToken);

            return Ok(response);
        }

        [HttpPost("revoke_token")]
        public async Task<IActionResult> RevokeToken()
        {
            //Accept refresh token in cookie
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
            var cookieOptions = new CookieOptions()
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddDays(7)
            };
            Response.Cookies.Append(REFRESH_TOKEN_COOKIE, token, cookieOptions);
        }
    }
}