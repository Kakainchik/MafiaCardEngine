using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using System.Text.RegularExpressions;
using WebServer.Resources;
using WebServer.Shared.Model;
using WebServer.Shared.Contracts;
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
        private const int MAX_BYTES = 300 * 1024;

        // Nickname is a display name: any printable text, 3-24 chars(no control characters).
        private static readonly Regex NickRegex = new(@"^[^\p{C}]{3,24}$", RegexOptions.Compiled);

        private readonly IUserService userService;
        private readonly AvatarStorageService avatarService;

        public ProfileController(IUserService userService,
            AvatarStorageService avatarService)
        {
            this.userService = userService;
            this.avatarService = avatarService;
        }

        [HttpGet("avatar/{userId:long}")]
        public IActionResult GetAvatar([FromRoute] long userId)
        {
            AvatarFileInfo? avatar = avatarService.GetAvatar(userId);
            if(avatar is null)
            {
                return NoContent();
            }

            return PhysicalFile(
                avatar.FullPath,
                avatar.ContentType,
                avatar.LastModified,
                new EntityTagHeaderValue($"\"{avatar.LastModified.Ticks}\""));
        }

        [Authorize(Policy = "NotGuest")]
        [HttpPut("avatar")]
        [RequestSizeLimit(MAX_BYTES + 1024)]
        public async Task<IActionResult> PutAvatar()
        {
            long userId = this.GetCurrentUserId();
            if(userId < 0)
            {
                return Forbid(ServerErrors.RegisteredUsersOnly);
            }

            using MemoryStream ms = new();
            await Request.Body.CopyToAsync(ms);
            byte[] b = ms.ToArray();
            if(b.Length < 16 || b.Length > MAX_BYTES)
            {
                return BadRequest(ServerErrors.AvatarTooLarge);
            }

            string? ext = DetectImageExtension(b);
            if(ext is null)
            {
                return BadRequest(ServerErrors.AvatarTypeInvalid);
            }

            await avatarService.SaveAvatarAsync(userId, b, ext);
            return Ok(new { size = b.Length });
        }

        [Authorize(Policy = "NotGuest")]
        [HttpDelete("avatar")]
        public IActionResult DeleteAvatar()
        {
            long userId = this.GetCurrentUserId();
            if(userId < 0)
            {
                return Forbid(ServerErrors.RegisteredUsersOnly);
            }

            avatarService.DeleteAvatar(userId);
            return Ok();
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            long userId = this.GetCurrentUserId();
            if(userId < 0)
            {
                return Forbid(ServerErrors.RegisteredUsersOnly);
            }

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
            if(userId < 0)
            {
                return Forbid(ServerErrors.RegisteredUsersOnly);
            }

            Result result = await userService.UpdateNickname(userId, request.Nickname);

            return !result.IsSuccess ? Ok() : this.MapError(result.Error);
        }

        private static string? DetectImageExtension(ReadOnlySpan<byte> bytes)
        {
            // RIFF....WEBP
            if(bytes.Length >= 12 &&
                bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
                bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
            {
                return ".webp";
            }

            // JPEG SOI marker
            if(bytes.Length >= 3 &&
                bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            {
                return ".jpg";
            }

            return null;
        }
    }
}