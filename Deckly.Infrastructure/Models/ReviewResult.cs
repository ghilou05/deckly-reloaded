namespace Deckly.Infrastructure.Models
{
    public enum ReviewOutcome
    {
        Correct,
        Incorrect
    }
    public class ReviewResult
    {
        public int Id { get; set; }
        public int CardId { get; set; }
        public Card Card { get; set; } = null!;
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public ReviewOutcome Outcome { get; set; }
        public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;
    }
}
