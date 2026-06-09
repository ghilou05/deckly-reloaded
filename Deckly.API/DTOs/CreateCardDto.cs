namespace Deckly.API.DTOs
{
    public class CreateCardDto
    {
        public string Front { get; set; } = string.Empty;
        public string? Back { get; set; }
        public int DeckId { get; set; }
    }
}