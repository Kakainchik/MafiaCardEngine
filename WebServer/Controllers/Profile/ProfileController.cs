using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using System.Security.Claims;
using System.Text.RegularExpressions;
using WebServer.Controllers.Authentication;
using WebServer.Helpers;
using WebServer.Model.User;
using WebServer.Services;
using WebServer.Resources;

namespace WebServer.Controllers.Profile
{
    /// <summary>
    /// Profile: nickname change and avatar files. One file per player: {AVATAR_DIR}/{userId}.webp|jpg
    ///(client crops to 512x512 and encodes WebP; the server only validates type and size).
    /// </summary>
    [Route("api/profile")]
    [ApiController]
    public class ProfileController : ControllerBase
    {
        private const int MaxBytes = 300 * 1024;
        private static readonly string[] Exts = { ".webp", ".jpg" };
        // Nickname is a display name: any printable text, 1-24 chars(no control characters).
        private static readonly Regex NickRegex = new(@"^[^\p{C}]{1,24}$", RegexOptions.Compiled);

        private static string Dir => Environment.GetEnvironmentVariable("AVATAR_DIR") is { Length: > 0 } d
            ? d : Path.Combine(AppContext.BaseDirectory, "data", "avatars");

        private readonly IUserRepository users;
        private readonly IJwtService jwt;
        private readonly GameStatsRecorder recorder;

        public ProfileController(IUserRepository users, IJwtService jwt, GameStatsRecorder recorder)
        {
            this.recorder = recorder;
            this.users = users;
            this.jwt = jwt;
        }

        public class NicknameRequest { public string? Nickname { get; set; } }

        private ulong CurrentId => ulong.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private static void RemoveFiles(ulong id)
        {
            foreach(string ext in Exts)
            {
                string p = Path.Combine(Dir, id + ext);
                if(System.IO.File.Exists(p)) System.IO.File.Delete(p);
            }
        }

        [HttpGet("avatar/{id:long}")]
        public IActionResult GetAvatar(long id)
        {
            foreach(string ext in Exts)
            {
                string p = Path.Combine(Dir, id + ext);
                if(!System.IO.File.Exists(p)) continue;
                DateTimeOffset modified = new(System.IO.File.GetLastWriteTimeUtc(p));
                return PhysicalFile(p, ext == ".webp" ? "image/webp" : "image/jpeg", modified,
                    new EntityTagHeaderValue($"\"{modified.Ticks}\""));
            }
            return NotFound();
        }

        [Authorize]
        [HttpPut("avatar")]
        [RequestSizeLimit(MaxBytes + 1024)]
        public async Task<IActionResult> PutAvatar()
        {
            using MemoryStream ms = new();
            await Request.Body.CopyToAsync(ms);
            byte[] b = ms.ToArray();
            if(b.Length < 16 || b.Length > MaxBytes)
                return BadRequest(new { error = ParanoiaMessages.GetCurrent("AvatarTooLarge") });

            string? ext = null;
            if(b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) ext = ".webp";
            else if(b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) ext = ".jpg";
            if(ext is null) return BadRequest(new { error = ParanoiaMessages.GetCurrent("AvatarTypeInvalid") });

            ulong id = CurrentId;
            Directory.CreateDirectory(Dir);
            string tmp = Path.Combine(Dir, $"{id}.{Guid.NewGuid():N}.tmp");
            await System.IO.File.WriteAllBytesAsync(tmp, b);
            RemoveFiles(id);
            System.IO.File.Move(tmp, Path.Combine(Dir, id + ext), true);
            return Ok(new { size = b.Length });
        }

        [Authorize]
        [HttpDelete("avatar")]
        public IActionResult DeleteAvatar()
        {
            RemoveFiles(CurrentId);
            return Ok();
        }

        [Authorize]
        [HttpGet("stats")]
        public async Task<IActionResult> Stats() => Ok(await recorder.GetStatsAsync(CurrentId));

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            UserEntity? user = await users.GetUser((long)CurrentId);
            if(user is null) return Unauthorized();
            return Ok(new { id = user.Id, login = user.Username, nickname = user.Nickname ?? user.Username,
                            isAdmin = AdminAuth.IsAdminName(user.Username) });
        }

        [Authorize]
        [HttpPost("nickname")]
        public async Task<IActionResult> ChangeNickname([FromBody] NicknameRequest? request)
        {
                        string name =(request?.Nickname ?? string.Empty).Trim();
            if(!NickRegex.IsMatch(name))
                return BadRequest(new { error = ParanoiaMessages.GetCurrent("ProfileNicknameInvalid") });
            if(AdminAuth.IsAdminName(name))
                return Conflict(new { error = ParanoiaMessages.GetCurrent("ReservedNickname") });

            UserEntity? user = await users.GetUser((long)CurrentId);
            if(user is null) return Unauthorized();
            bool isAdmin = AdminAuth.IsAdminName(user.Username);

            user.Nickname = name;
            await users.UpdateUser(user);

            // The host keeps admin rights after a nickname change.
            string token = jwt.GenerateJwtToken(user.Id, user.Nickname, isAdmin);
            return Ok(new AuthenticationResponse(user.Id, user.Nickname, token, string.Empty, isAdmin));
        }
    }
}
