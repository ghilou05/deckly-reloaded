using Deckly.Infrastructure.Models;

namespace Deckly.Infrastructure.Interfaces;

public interface IDeckRepository
{
    Task<IEnumerable<Deck>> GetAllAsync(int userId);
    Task<Deck?> GetByIdAsync(int id, int userId);
    Task<Deck> CreateAsync(Deck deck);
    Task<Deck?> UpdateAsync(Deck deck);
    Task<bool> DeleteAsync(int id, int userId);
}