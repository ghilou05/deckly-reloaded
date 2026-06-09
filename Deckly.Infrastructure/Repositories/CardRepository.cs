using Deckly.Infrastructure.Data;
using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Infrastructure.Repositories;

public class CardRepository : ICardRepository
{
    private readonly DecklyDbContext _context;

    public CardRepository(DecklyDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Card>> GetByDeckIdAsync(int deckId)
        => await _context.Cards.Where(c => c.DeckId == deckId).ToListAsync();

    public async Task<Card?> GetByIdAsync(int id)
        => await _context.Cards.FirstOrDefaultAsync(c => c.Id == id);

    public async Task<Card> CreateAsync(Card card)
    {
        _context.Cards.Add(card);
        await _context.SaveChangesAsync();
        return card;
    }

    public async Task<Card?> UpdateAsync(Card card)
    {
        var existing = await _context.Cards.FindAsync(card.Id);
        if (existing is null) return null;

        existing.Front = card.Front;
        existing.Back = card.Back;
        existing.IntervalDays = card.IntervalDays;
        existing.NextReviewDate = card.NextReviewDate;
        existing.ReviewCount = card.ReviewCount;
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var card = await _context.Cards.FindAsync(id);
        if (card is null) return false;

        _context.Cards.Remove(card);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<Card>> GetDueCardsAsync(int deckId)
        => await _context.Cards
            .Where(c => c.DeckId == deckId && c.NextReviewDate <= DateTime.UtcNow)
            .ToListAsync();

    public async Task<Card?> GetByFrontAndDeckIdAsync(string front, int deckId)
        => await _context.Cards
            .FirstOrDefaultAsync(c => c.Front == front && c.DeckId == deckId);
}