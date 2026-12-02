using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace WebServer.Shared.Common.Contracts
{
    public class GuestSignInRequest
    {
        [Required]
        [MinLength(3)]
        [MaxLength(20)]
        //[GeneratedRegex(@"^[a-zA-Z0-9_]{3,16}$")]
        public required string Username { get; init; }
    }

    public class SignInRequest
    {
        [Required]
        [MinLength(3)]
        [MaxLength(20)]
        //[GeneratedRegex(@"^[a-zA-Z0-9_]{3,16}$")]
        public required string Username { get; init; }

        [Required]
        [MinLength(6)]
        [MaxLength(100)]
        public required string Password { get; init; }
    }

    public class SignUpRequest
    {
        [Required]
        [MinLength(3)]
        [MaxLength(20)]
        //[GeneratedRegex(@"^[a-zA-Z0-9_]{3,16}$")]
        public required string Username { get; init; }

        [Required]
        [MinLength(6)]
        [MaxLength(100)]
        public required string Password { get; init; }

        [Required]
        [MaxLength(6)]
        public required string InviteCode { get; init; }

        [MinLength(3)]
        [MaxLength(20)]
        //[GeneratedRegex(@"^[\p{L}\p{N}_\-]{3,16}$")]
        public string? Nickname { get; }
    }
}