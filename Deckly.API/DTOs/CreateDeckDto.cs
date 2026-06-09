namespace Deckly.API.DTOs
{
    public class CreateDeckDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsAutomatic { get; set; } = false;
        public string Language { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = "English";
    }
}