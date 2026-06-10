namespace Deckly.API.DTOs {
    public class CardResponseDto
    {
        public int Id { get; set; }
        public string Front { get; set; } = string.Empty;
        public string Back { get; set; } = string.Empty;
        public int DeckId { get; set; }
        public int IntervalDays { get; set; }
        public DateTime NextReviewDate { get; set; }
        public int ReviewCount { get; set; }
    }
}