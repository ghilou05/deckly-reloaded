using System.Text.Json.Serialization;

namespace Deckly.Infrastructure.Models
{
    public class Deck
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsAutomatic { get; set; } = false;
        public string Language { get; set; } = string.Empty;
        public string SourceLanguage { get; set; } = "English";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int UserId { get; set; }
        [JsonIgnore]
        public User User { get; set; } = null!;
        [JsonIgnore]
        public ICollection<Card> Cards { get; set; } = new List<Card>();

    }
}
