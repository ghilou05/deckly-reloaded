using System.Text.Json.Serialization;

namespace Deckly.Infrastructure.Models
{
    public class Card
    {
        public int Id { get; set; }
        public string Front { get; set; } = string.Empty;
        public string Back { get; set; } = string.Empty;
        public int DeckId { get; set; }
        [JsonIgnore]
        public Deck Deck { get; set; } = null!;
        public int IntervalDays { get; set; } = 1;
        public DateTime NextReviewDate { get; set; } = DateTime.UtcNow;
        public int ReviewCount { get; set; } = 0;
    }
}
