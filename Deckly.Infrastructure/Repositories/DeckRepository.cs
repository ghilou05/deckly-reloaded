using Deckly.Infrastructure.Data;
using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Infrastructure.Repositories;

public class DeckRepository : IDeckRepository
{
    private readonly DecklyDbContext _context;

    public DeckRepository(DecklyDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Deck>> GetAllAsync(int userId)
        => await _context.Decks
            .Where(d => d.UserId == userId)
            .Include(d => d.Cards)
            .ToListAsync();

    public async Task<Deck?> GetByIdAsync(int id, int userId)
        => await _context.Decks
            .Include(d => d.Cards)
            .FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);

    public async Task<Deck> CreateAsync(Deck deck)
    {
        _context.Decks.Add(deck);
        await _context.SaveChangesAsync();
        return deck;
    }

    public async Task<Deck?> UpdateAsync(Deck deck)
    {
        var existing = await _context.Decks.FindAsync(deck.Id);
        if (existing is null || existing.UserId != deck.UserId) return null;

        existing.Name = deck.Name;
        existing.Description = deck.Description;
        existing.Language = deck.Language;
        existing.IsAutomatic = deck.IsAutomatic;
        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id, int userId)
    {
        var deck = await _context.Decks.FindAsync(id);
        if (deck is null || deck.UserId != userId) return false;

        _context.Decks.Remove(deck);
        await _context.SaveChangesAsync();
        return true;
    }
}