using Deckly.Infrastructure.Data;
using Deckly.Infrastructure.Models;
using Deckly.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Tests;

public class CardRepositoryTests
{
    private static DecklyDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<DecklyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static async Task<Deck> SeedDeckAsync(DecklyDbContext ctx, int userId = 1)
    {
        var deck = new Deck { UserId = userId, Name = "Test Deck", Language = "fr", SourceLanguage = "en" };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();
        return deck;
    }

    [Fact]
    public async Task GetByDeckIdAsync_ReturnsAllCardsForGivenDeck()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);
        ctx.Cards.AddRange(
            new Card { DeckId = deck.Id, Front = "Q1", Back = "A1" },
            new Card { DeckId = deck.Id, Front = "Q2", Back = "A2" }
        );
        await ctx.SaveChangesAsync();

        var result = (await new CardRepository(ctx).GetByDeckIdAsync(deck.Id)).ToList();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetByDeckIdAsync_ReturnsEmptyList_WhenDeckHasNoCards()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);

        var result = await new CardRepository(ctx).GetByDeckIdAsync(deck.Id);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsCorrectCard()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);
        var card = new Card { DeckId = deck.Id, Front = "Hello", Back = "Bonjour" };
        ctx.Cards.Add(card);
        await ctx.SaveChangesAsync();

        var result = await new CardRepository(ctx).GetByIdAsync(card.Id);

        Assert.NotNull(result);
        Assert.Equal("Hello", result.Front);
        Assert.Equal("Bonjour", result.Back);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenCardDoesNotExist()
    {
        using var ctx = CreateContext();

        var result = await new CardRepository(ctx).GetByIdAsync(999);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateAsync_PersistsCardAndReturnsWithGeneratedId()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);
        var card = new Card { DeckId = deck.Id, Front = "Cat", Back = "Chat" };

        var result = await new CardRepository(ctx).CreateAsync(card);

        Assert.True(result.Id > 0);
        Assert.Equal(1, await ctx.Cards.CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFrontBackIntervalDaysNextReviewDateAndReviewCount()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);
        var card = new Card { DeckId = deck.Id, Front = "Old", Back = "Vieux", IntervalDays = 1, ReviewCount = 0 };
        ctx.Cards.Add(card);
        await ctx.SaveChangesAsync();

        var newDate = DateTime.UtcNow.AddDays(4);
        var update = new Card { Id = card.Id, DeckId = deck.Id, Front = "New", Back = "Nouveau", IntervalDays = 4, NextReviewDate = newDate, ReviewCount = 3 };
        var result = await new CardRepository(ctx).UpdateAsync(update);

        Assert.NotNull(result);
        Assert.Equal("New", result.Front);
        Assert.Equal("Nouveau", result.Back);
        Assert.Equal(4, result.IntervalDays);
        Assert.Equal(newDate, result.NextReviewDate);
        Assert.Equal(3, result.ReviewCount);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenCardDoesNotExist()
    {
        using var ctx = CreateContext();
        var update = new Card { Id = 999, DeckId = 1, Front = "X", Back = "Y" };

        var result = await new CardRepository(ctx).UpdateAsync(update);

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_RemovesCardAndReturnsTrue()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);
        var card = new Card { DeckId = deck.Id, Front = "Q", Back = "A" };
        ctx.Cards.Add(card);
        await ctx.SaveChangesAsync();

        var result = await new CardRepository(ctx).DeleteAsync(card.Id);

        Assert.True(result);
        Assert.Equal(0, await ctx.Cards.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenCardDoesNotExist()
    {
        using var ctx = CreateContext();

        var result = await new CardRepository(ctx).DeleteAsync(999);

        Assert.False(result);
    }

    [Fact]
    public async Task GetDueCardsAsync_ReturnsOnlyCardsWhereNextReviewDateIsInThePastOrNow()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);
        var dueCard = new Card { DeckId = deck.Id, Front = "Due", Back = "A", NextReviewDate = DateTime.UtcNow.AddDays(-1) };
        var notDueCard = new Card { DeckId = deck.Id, Front = "NotDue", Back = "B", NextReviewDate = DateTime.UtcNow.AddDays(1) };
        ctx.Cards.AddRange(dueCard, notDueCard);
        await ctx.SaveChangesAsync();

        var result = (await new CardRepository(ctx).GetDueCardsAsync(deck.Id)).ToList();

        Assert.Single(result);
        Assert.Equal(dueCard.Id, result[0].Id);
    }

    [Fact]
    public async Task GetDueCardsAsync_DoesNotReturnCards_WhereNextReviewDateIsInTheFuture()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);
        ctx.Cards.Add(new Card { DeckId = deck.Id, Front = "Future", Back = "A", NextReviewDate = DateTime.UtcNow.AddDays(5) });
        await ctx.SaveChangesAsync();

        var result = await new CardRepository(ctx).GetDueCardsAsync(deck.Id);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetDueCardsAsync_ReturnsEmptyList_WhenNoCardsAreDue()
    {
        using var ctx = CreateContext();
        var deck = await SeedDeckAsync(ctx);

        var result = await new CardRepository(ctx).GetDueCardsAsync(deck.Id);

        Assert.Empty(result);
    }
}
