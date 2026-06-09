using Deckly.Infrastructure.Models;

namespace Deckly.Infrastructure.Interfaces;

public interface ICardRepository
{
    Task<IEnumerable<Card>> GetByDeckIdAsync(int deckId);
    Task<Card?> GetByIdAsync(int id);
    Task<Card> CreateAsync(Card card);
    Task<Card?> UpdateAsync(Card card);
    Task<bool> DeleteAsync(int id);
    Task<IEnumerable<Card>> GetDueCardsAsync(int deckId);
}