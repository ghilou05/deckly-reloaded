using Deckly.Infrastructure.Models;

namespace Deckly.API.DTOs
{
    public class SubmitReviewDto
    {
        public int CardId { get; set; }
        public ReviewOutcome Outcome { get; set; }
    }
}