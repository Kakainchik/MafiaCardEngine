using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using System.Text.RegularExpressions;
using WebServer.Resources;
using WebServer.Services.ParanoiaCorp;
using WebServer.Shared.Common.Model;
using WebServer.Shared.Common.Contracts;
using WebServer.Services;
using WebServer.Helpers;

namespace WebServer.Controllers
{
    /// <summary>
    /// Profile: nickname change and avatar files. One file per player: {AVATAR_DIR}/{userId}.webp|jpg
    /// (client crops to 512x512 and encodes WebP; the server only validates type and size).
    /// </summary>
    [Route("api/profile")]
    [ApiController]
    public class ProfileController : ControllerBase
    {
        private const int MaxBytes = 300 * 1024;
        private static readonly string[] Exts = { ".webp", ".jpg" };
        // Nickname is a display name: any printable text, 3-24 chars(no control characters).
        private static readonly Regex NickRegex = new(@"^[^\p{C}]{3,24}$", RegexOptions.Compiled);

        private static string Dir => Environment.GetEnvironmentVariable("AVATAR_DIR") is { Length: > 0 } d
            ? d : Path.Combine(AppContext.BaseDirectory, "data", "avatars");

        private readonly IUserService userService;
        private readonly GameStatsRecorder recorder;

        public ProfileController(IUserService userService, GameStatsRecorder recorder)
        {
            this.recorder = recorder;
            this.userService = userService;
        }

        private static void RemoveFiles(long id)
        {
            foreach(string ext in Exts)
            {
                string p = Path.Combine(Dir, id + ext);
                if(System.IO.File.Exists(p)) System.IO.File.Delete(p);
            }
        }

        [HttpGet("avatar/{userId:long}")]
        public IActionResult GetAvatar([FromRoute] long userId)
        {
            foreach(string ext in Exts)
            {
                string p = Path.Combine(Dir, userId + ext);
                if(!System.IO.File.Exists(p))
                    continue;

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
            {
                return BadRequest(ServerErrors.AvatarTooLarge);
            }

            string? ext = null;
            if(b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50)
            {
                ext = ".webp";
            }
            else if(b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
            {
                ext = ".jpg";
            }

            if(ext is null)
            {
                return BadRequest(ServerErrors.AvatarTypeInvalid);
            }

            long userId = this.GetCurrentUserId();
            Directory.CreateDirectory(Dir);
            string tmp = Path.Combine(Dir, $"{userId}.{Guid.NewGuid():N}.tmp");
            await System.IO.File.WriteAllBytesAsync(tmp, b);
            RemoveFiles(userId);
            System.IO.File.Move(tmp, Path.Combine(Dir, userId + ext), true);
            return Ok(new { size = b.Length });
        }

        [Authorize]
        [HttpDelete("avatar")]
        public IActionResult DeleteAvatar()
        {
            long userId = this.GetCurrentUserId();
            RemoveFiles(userId);
            return Ok();
        }

        [Authorize]
        [HttpGet("stats")]
        public async Task<IActionResult> Stats()
        {
            long userId = this.GetCurrentUserId();
            object stats = await recorder.GetStatsAsync(userId);
            return Ok(stats);
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            long userId = this.GetCurrentUserId();
            UserProfileDTO? user = await userService.GetUser(userId);
            if(user is null)
            {
                return Unauthorized();
            }

            return Ok(user);
        }

        [Authorize]
        [HttpPost("nickname")]
        public async Task<IActionResult> ChangeNickname([FromBody] NicknameRequest request)
        {
            string name = (request.Nickname ?? string.Empty).Trim();
            if(!NickRegex.IsMatch(name))
            {
                return BadRequest(ServerErrors.InvalidNickname);
            }

            long userId = this.GetCurrentUserId();
            Result result = await userService.UpdateNickname(userId, request.Nickname);

            return !result.IsSuccess ? Ok() : this.MapError(result.Error);
        }
    }
}