using System.Text.Json.Serialization;

namespace Deckly.Infrastructure.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [JsonIgnore]
        public ICollection<Deck> Decks { get; set; } = new List<Deck>();
    }
}