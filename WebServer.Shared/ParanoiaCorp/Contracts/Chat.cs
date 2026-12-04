using GameLogic.ParanoiaCorp.Attributes;
using System.ComponentModel.DataAnnotations;

namespace WebServer.Shared.ParanoiaCorp.Contracts
{
    public class SendChatMessageRequest
    {
        [Required]
        public required ChatScope Scope { get; init; }

        [Required]
        [MinLength(1)]
        [MaxLength(100)]
        public string Message { get; init; } = string.Empty;
    }
}