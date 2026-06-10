using Deckly.Infrastructure.Data;
using Deckly.Infrastructure.Models;
using Deckly.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Tests;

public class ReviewResultRepositoryTests
{
    private static DecklyDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<DecklyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static async Task<(User user, Deck deck, Card card)> SeedAsync(DecklyDbContext ctx)
    {
        var user = new User { Username = "testuser", PasswordHash = "hash" };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();

        var deck = new Deck { UserId = user.Id, Name = "Deck", Language = "fr", SourceLanguage = "en" };
        ctx.Decks.Add(deck);
        await ctx.SaveChangesAsync();

        var card = new Card { DeckId = deck.Id, Front = "Q", Back = "A" };
        ctx.Cards.Add(card);
        await ctx.SaveChangesAsync();

        return (user, deck, card);
    }

    [Fact]
    public async Task CreateAsync_PersistsReviewResultAndReturnsItWithGeneratedId()
    {
        using var ctx = CreateContext();
        var (user, _, card) = await SeedAsync(ctx);
        var reviewResult = new ReviewResult { CardId = card.Id, UserId = user.Id, Outcome = ReviewOutcome.Correct };

        var result = await new ReviewResultRepository(ctx).CreateAsync(reviewResult);

        Assert.True(result.Id > 0);
        Assert.Equal(1, await ctx.ReviewResults.CountAsync());
    }

    [Fact]
    public async Task GetByCardIdAsync_ReturnsAllResultsForCard_OrderedByMostRecentFirst()
    {
        using var ctx = CreateContext();
        var (user, _, card) = await SeedAsync(ctx);
        var now = DateTime.UtcNow;
        ctx.ReviewResults.AddRange(
            new ReviewResult { CardId = card.Id, UserId = user.Id, Outcome = ReviewOutcome.Correct, ReviewedAt = now.AddMinutes(-10) },
            new ReviewResult { CardId = card.Id, UserId = user.Id, Outcome = ReviewOutcome.Incorrect, ReviewedAt = now.AddMinutes(-1) }
        );
        await ctx.SaveChangesAsync();

        var result = (await new ReviewResultRepository(ctx).GetByCardIdAsync(card.Id)).ToList();

        Assert.Equal(2, result.Count);
        Assert.True(result[0].ReviewedAt > result[1].ReviewedAt);
    }

    [Fact]
    public async Task GetByCardIdAsync_ReturnsEmptyList_WhenCardHasNoReviews()
    {
        using var ctx = CreateContext();
        var (_, _, card) = await SeedAsync(ctx);

        var result = await new ReviewResultRepository(ctx).GetByCardIdAsync(card.Id);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByUserIdAsync_ReturnsAllResultsForGivenUser()
    {
        using var ctx = CreateContext();
        var (user, _, card) = await SeedAsync(ctx);
        ctx.ReviewResults.AddRange(
            new ReviewResult { CardId = card.Id, UserId = user.Id, Outcome = ReviewOutcome.Correct, ReviewedAt = DateTime.UtcNow },
            new ReviewResult { CardId = card.Id, UserId = user.Id, Outcome = ReviewOutcome.Incorrect, ReviewedAt = DateTime.UtcNow }
        );
        await ctx.SaveChangesAsync();

        var result = (await new ReviewResultRepository(ctx).GetByUserIdAsync(user.Id)).ToList();

        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.Equal(user.Id, r.UserId));
    }

    [Fact]
    public async Task GetByUserAndDeckAsync_ReturnsOnlyResultsForCardsInSpecifiedDeck()
    {
        using var ctx = CreateContext();
        var (user, deck, card) = await SeedAsync(ctx);

        var otherDeck = new Deck { UserId = user.Id, Name = "Other Deck", Language = "es", SourceLanguage = "en" };
        ctx.Decks.Add(otherDeck);
        await ctx.SaveChangesAsync();
        var otherCard = new Card { DeckId = otherDeck.Id, Front = "Q2", Back = "A2" };
        ctx.Cards.Add(otherCard);
        await ctx.SaveChangesAsync();

        ctx.ReviewResults.AddRange(
            new ReviewResult { CardId = card.Id, UserId = user.Id, Outcome = ReviewOutcome.Correct, ReviewedAt = DateTime.UtcNow },
            new ReviewResult { CardId = otherCard.Id, UserId = user.Id, Outcome = ReviewOutcome.Incorrect, ReviewedAt = DateTime.UtcNow }
        );
        await ctx.SaveChangesAsync();

        var result = (await new ReviewResultRepository(ctx).GetByUserAndDeckAsync(user.Id, deck.Id)).ToList();

        Assert.Single(result);
        Assert.Equal(card.Id, result[0].CardId);
    }

    [Fact]
    public async Task GetByUserAndDeckAsync_DoesNotReturnResultsFromOtherDecks()
    {
        using var ctx = CreateContext();
        var (user, deck, _) = await SeedAsync(ctx);

        var otherDeck = new Deck { UserId = user.Id, Name = "Other Deck", Language = "es", SourceLanguage = "en" };
        ctx.Decks.Add(otherDeck);
        await ctx.SaveChangesAsync();
        var otherCard = new Card { DeckId = otherDeck.Id, Front = "Q2", Back = "A2" };
        ctx.Cards.Add(otherCard);
        await ctx.SaveChangesAsync();

        ctx.ReviewResults.Add(new ReviewResult { CardId = otherCard.Id, UserId = user.Id, Outcome = ReviewOutcome.Correct, ReviewedAt = DateTime.UtcNow });
        await ctx.SaveChangesAsync();

        var result = await new ReviewResultRepository(ctx).GetByUserAndDeckAsync(user.Id, deck.Id);

        Assert.Empty(result);
    }
}
