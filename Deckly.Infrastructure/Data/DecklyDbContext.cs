using Deckly.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Infrastructure.Data;

public class DecklyDbContext : DbContext
{
    public DecklyDbContext(DbContextOptions<DecklyDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Deck> Decks { get; set; }
    public DbSet<Card> Cards { get; set; }
    public DbSet<ReviewResult> ReviewResults { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasMany(u => u.Decks)
            .WithOne(d => d.User)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Deck>()
            .HasMany(d => d.Cards)
            .WithOne(c => c.Deck)
            .HasForeignKey(c => c.DeckId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ReviewResult>()
            .HasOne(r => r.Card)
            .WithMany()
            .HasForeignKey(r => r.CardId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ReviewResult>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}