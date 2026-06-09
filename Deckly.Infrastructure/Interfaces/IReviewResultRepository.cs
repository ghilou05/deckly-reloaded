using Deckly.Infrastructure.Models;

namespace Deckly.Infrastructure.Interfaces;

public interface IReviewResultRepository
{
    Task<ReviewResult> CreateAsync(ReviewResult reviewResult);
    Task<IEnumerable<ReviewResult>> GetByCardIdAsync(int cardId);
    Task<IEnumerable<ReviewResult>> GetByUserIdAsync(int userId);
    Task<IEnumerable<ReviewResult>> GetByUserAndDeckAsync(int userId, int deckId);
}