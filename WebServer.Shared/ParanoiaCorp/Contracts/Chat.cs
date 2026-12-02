using GameLogic.ParanoiaCorp.Attributes;
using System.ComponentModel.DataAnnotations;

namespace WebServer.Shared.ParanoiaCorp.Contracts
{
    public class SendChatMessageRequest
    {
        public ChatScope Scope { get; }

        [MaxLength(100)]
        public string Message { get; } = string.Empty;
    }
}