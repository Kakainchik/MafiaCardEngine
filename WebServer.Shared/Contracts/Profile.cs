using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace WebServer.Shared.Contracts
{
    public class NicknameRequest
    {
        [MinLength(3)]
        [MaxLength(20)]
        //[GeneratedRegex(@"^[^\p{C}]{3,24}$")]
        public string? Nickname { get; }
    }
}