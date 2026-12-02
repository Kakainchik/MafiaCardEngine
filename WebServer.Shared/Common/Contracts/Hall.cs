using System.ComponentModel.DataAnnotations;

namespace WebServer.Shared.Common.Contracts
{
    public class CreateRoomRequest
    {
        [Required]
        [MinLength(1)]
        public string Title { get; } = string.Empty;

        [MaxLength(50)]
        public string? Description { get; }

        [Range(5, 50)]
        public int MaxSeats { get; }

        public GameSignature Game { get; }
    }
}