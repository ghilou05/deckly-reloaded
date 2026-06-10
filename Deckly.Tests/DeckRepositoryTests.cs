using Deckly.Infrastructure.Data;
using Deckly.Infrastructure.Models;
using Deckly.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Tests;

public class DeckRepositoryTests
{
    private static DecklyDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<DecklyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task GetAllAsync_ReturnsAllDecksForGivenUser()
    {
        using var ctx = CreateContext();
        ctx.Decks.AddRange(
            new Deck { UserId = 1, Name = "Deck A", Language = "fr", SourceLanguage = "en" },
            new Deck { UserId = 1, Name = "Deck B", Language = "es", SourceLanguage = "en" }
        );
        await ctx.SaveChangesAsync();

        var result = (await new DeckRepository(ctx).GetAllAsync(1)).ToList();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEmptyList_WhenUserHasNoDecks()
    {
        using var ctx = CreateContext();

        var result = await new DeckRepository(ctx).GetAllAsync(99);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAllAsync_DoesNotReturnDecks_BelongingToOtherUsers()
    {
        using var ctx = CreateContext();
        ctx.Decks.AddRange(
            new Deck { UserId = 1, Name = "User1 Deck", Language = "fr", SourceLanguage = "en" },
            new Deck { UserId = 2, Name = "User2 Deck", Language = "es", SourceLanguage = "en" }
        );
        await ctx.SaveChangesAsync();

        var result = (await new DeckRepository(ctx).GetAllAsync(1)).ToList();

        Assert.Single(result);
        Assert.Equal("User1 Deck", result[0].Name);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectDeck_ForCorrectUser()
    {
        using var ctx = CreateContext();
        var deck = new Deck { UserId = 1, Name = "My Deck", Language = "fr", SourceLanguage = "en" };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();

        var result = await new DeckRepository(ctx).GetByIdAsync(deck.Id, 1);

        Assert.NotNull(result);
        Assert.Equal("My Deck", result.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenDeckDoesNotExist()
    {
        using var ctx = CreateContext();

        var result = await new DeckRepository(ctx).GetByIdAsync(999, 1);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenDeckBelongsToDifferentUser()
    {
        using var ctx = CreateContext();
        var deck = new Deck { UserId = 2, Name = "Other User's Deck", Language = "fr", SourceLanguage = "en" };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();

        var result = await new DeckRepository(ctx).GetByIdAsync(deck.Id, 1);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_PersistsDeckAndReturnsWithGeneratedId()
    {
        using var ctx = CreateContext();
        var deck = new Deck { UserId = 1, Name = "New Deck", Language = "fr", SourceLanguage = "en" };

        var result = await new DeckRepository(ctx).CreateAsync(deck);

        Assert.True(result.Id > 0);
        Assert.Equal(1, await ctx.Decks.CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_UpdatesNameDescriptionLanguageAndIsAutomatic()
    {
        using var ctx = CreateContext();
        var deck = new Deck { UserId = 1, Name = "Old Name", Description = "Old Desc", Language = "fr", SourceLanguage = "en", IsAutomatic = false };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();

        var update = new Deck { Id = deck.Id, UserId = 1, Name = "New Name", Description = "New Desc", Language = "de", SourceLanguage = "en", IsAutomatic = true };
        var result = await new DeckRepository(ctx).UpdateAsync(update);

        Assert.NotNull(result);
        Assert.Equal("New Name", result.Name);
        Assert.Equal("New Desc", result.Description);
        Assert.Equal("de", result.Language);
        Assert.True(result.IsAutomatic);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenDeckDoesNotExist()
    {
        using var ctx = CreateContext();
        var update = new Deck { Id = 999, UserId = 1, Name = "Ghost", Language = "fr", SourceLanguage = "en" };

        var result = await new DeckRepository(ctx).UpdateAsync(update);

        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenDeckBelongsToDifferentUser()
    {
        using var ctx = CreateContext();
        var deck = new Deck { UserId = 2, Name = "Their Deck", Language = "fr", SourceLanguage = "en" };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();

        var update = new Deck { Id = deck.Id, UserId = 1, Name = "Hijacked", Language = "fr", SourceLanguage = "en" };
        var result = await new DeckRepository(ctx).UpdateAsync(update);

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_RemovesDeckAndReturnsTrue()
    {
        using var ctx = CreateContext();
        var deck = new Deck { UserId = 1, Name = "To Delete", Language = "fr", SourceLanguage = "en" };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();

        var result = await new DeckRepository(ctx).DeleteAsync(deck.Id, 1);

        Assert.True(result);
        Assert.Equal(0, await ctx.Decks.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenDeckDoesNotExist()
    {
        using var ctx = CreateContext();

        var result = await new DeckRepository(ctx).DeleteAsync(999, 1);

        Assert.False(result);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenDeckBelongsToDifferentUser()
    {
        using var ctx = CreateContext();
        var deck = new Deck { UserId = 2, Name = "Other Deck", Language = "fr", SourceLanguage = "en" };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();

        var result = await new DeckRepository(ctx).DeleteAsync(deck.Id, 1);

        Assert.False(result);
        Assert.Equal(1, await ctx.Decks.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_CascadesAndRemovesAllCardsInTheDeck()
    {
        using var ctx = CreateContext();
        var deck = new Deck { UserId = 1, Name = "With Cards", Language = "fr", SourceLanguage = "en" };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();

        ctx.Cards.AddRange(
            new Card { DeckId = deck.Id, Front = "Q1", Back = "A1" },
            new Card { DeckId = deck.Id, Front = "Q2", Back = "A2" }
        );
        await ctx.SaveChangesAsync();

        await new DeckRepository(ctx).DeleteAsync(deck.Id, 1);

        Assert.Equal(0, await ctx.Cards.CountAsync());
    }
}
