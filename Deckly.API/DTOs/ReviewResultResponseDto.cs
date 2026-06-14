using Deckly.Infrastructure.Models;

namespace Deckly.API.DTOs
{
    public class ReviewResultResponseDto
    {
        public int Id { get; set; }
        public int CardId { get; set; }
        public int UserId { get; set; }
        public ReviewOutcome Outcome { get; set; }
        public DateTime ReviewedAt { get; set; }
    }
}
