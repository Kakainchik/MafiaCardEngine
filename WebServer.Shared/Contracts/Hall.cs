using System.ComponentModel.DataAnnotations;

namespace WebServer.Shared.Contracts
{
    public class CreateRoomRequest
    {
        [Required]
        [MinLength(1)]
        [MaxLength(50)]
        public required string Title { get; init; }

        [MaxLength(50)]
        public string? Description { get; init; }

        [Range(5, 50)]
        public required int MaxSeats { get; init; }

        public required GameSignature Game { get; init; }
    }
}