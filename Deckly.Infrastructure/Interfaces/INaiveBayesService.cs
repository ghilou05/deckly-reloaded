using Deckly.Infrastructure.Models;

namespace Deckly.Infrastructure.Interfaces
{
    public interface INaiveBayesService
    {
        Task<Card?> GetNextCardAsync(int deckId, int userId);
    }
}