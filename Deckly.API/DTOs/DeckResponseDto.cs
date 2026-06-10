namespace Deckly.API.DTOs
{
    public class DeckResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsAutomatic { get; set; }
        public string Language { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<CardResponseDto> Cards { get; set; } = new();
        
    }
}