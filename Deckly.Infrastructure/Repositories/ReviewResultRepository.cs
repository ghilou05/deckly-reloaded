using Deckly.Infrastructure.Data;
using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Infrastructure.Repositories;

public class ReviewResultRepository : IReviewResultRepository
{
    private readonly DecklyDbContext _context;

    public ReviewResultRepository(DecklyDbContext context)
    {
        _context = context;
    }

    public async Task<ReviewResult> CreateAsync(ReviewResult reviewResult)
    {
        _context.ReviewResults.Add(reviewResult);
        await _context.SaveChangesAsync();
        return reviewResult;
    }

    public async Task<IEnumerable<ReviewResult>> GetByCardIdAsync(int cardId)
        => await _context.ReviewResults
            .Where(r => r.CardId == cardId)
            .OrderByDescending(r => r.ReviewedAt)
            .ToListAsync();

    public async Task<IEnumerable<ReviewResult>> GetByUserIdAsync(int userId)
        => await _context.ReviewResults
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.ReviewedAt)
            .ToListAsync();

    public async Task<IEnumerable<ReviewResult>> GetByUserAndDeckAsync(int userId, int deckId)
        => await _context.ReviewResults
            .Where(r => r.UserId == userId && r.Card.DeckId == deckId)
            .Include(r => r.Card)
            .OrderByDescending(r => r.ReviewedAt)
            .ToListAsync();
}