using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;
using Deckly.Infrastructure.Services;
using Moq;

namespace Deckly.Tests;

public class NaiveBayesServiceTests
{
    private readonly Mock<ICardRepository> _cardRepo = new();
    private readonly Mock<IReviewResultRepository> _reviewResultRepo = new();

    private NaiveBayesService CreateService() =>
        new(_cardRepo.Object, _reviewResultRepo.Object);

    [Fact]
    public async Task GetNextCardAsync_ReturnsNull_WhenDeckHasNoCards()
    {
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(new List<Card>());

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetNextCardAsync_ReturnsACardFromTheDeck_WhenNoReviewHistory()
    {
        var cards = new List<Card>
        {
            new() { Id = 1, Front = "Q1", Back = "A1" },
            new() { Id = 2, Front = "Q2", Back = "A2" }
        };
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(cards);
        _reviewResultRepo.Setup(r => r.GetByUserAndDeckAsync(1, 1)).ReturnsAsync(new List<ReviewResult>());

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.NotNull(result);
        Assert.Contains(cards, c => c.Id == result.Id);
    }

    [Fact]
    public async Task GetNextCardAsync_ReturnsCardWithLowestPredictedCorrectProbability()
    {
        // card1: 1 correct / 3 total → termAccuracy = 0.333
        // card2: 3 correct / 3 total → termAccuracy = 1.0
        // overall: 4 correct / 6 → overallAccuracy = 0.667
        // card1 score = (0.667 + 0.333) / 2 = 0.5   ← lowest, below 0.85 threshold
        // card2 score = (0.667 + 1.0)  / 2 = 0.833  ← also below threshold
        // prioritised list ordered by score → card1 is first
        var card1 = new Card { Id = 1, Front = "Q1", Back = "A1" };
        var card2 = new Card { Id = 2, Front = "Q2", Back = "A2" };
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(new List<Card> { card1, card2 });

        var history = new List<ReviewResult>
        {
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Correct },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Incorrect },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Incorrect },
            new() { CardId = 2, UserId = 1, Outcome = ReviewOutcome.Correct },
            new() { CardId = 2, UserId = 1, Outcome = ReviewOutcome.Correct },
            new() { CardId = 2, UserId = 1, Outcome = ReviewOutcome.Correct },
        };
        _reviewResultRepo.Setup(r => r.GetByUserAndDeckAsync(1, 1)).ReturnsAsync(history);

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.Equal(card1.Id, result!.Id);
    }

    [Fact]
    public async Task GetNextCardAsync_DeprioritisesCardsAboveThe085Threshold()
    {
        // card1: no history → score = 0.0 (prioritised)
        // card2: 10 correct / 10 → overallAccuracy = 1.0, termAccuracy = 1.0
        //   score = (1.0 + 1.0) / 2 = 1.0 (above threshold, deprioritised)
        // Only card1 in prioritised list → card1 returned
        var card1 = new Card { Id = 1, Front = "Q1", Back = "A1" };
        var card2 = new Card { Id = 2, Front = "Q2", Back = "A2" };
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(new List<Card> { card1, card2 });

        var history = Enumerable.Range(0, 10)
            .Select(_ => new ReviewResult { CardId = 2, UserId = 1, Outcome = ReviewOutcome.Correct })
            .ToList();
        _reviewResultRepo.Setup(r => r.GetByUserAndDeckAsync(1, 1)).ReturnsAsync(history);

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.Equal(card1.Id, result!.Id);
    }

    [Fact]
    public async Task GetNextCardAsync_ReturnsLowestScoringCard_WhenAllCardsAreAboveThreshold()
    {
        // card1: 10 correct / 10 → termAccuracy = 1.0
        // card2:  9 correct / 10 → termAccuracy = 0.9
        // overall: 19 / 20 = 0.95
        // card1 score = (0.95 + 1.0) / 2 = 0.975
        // card2 score = (0.95 + 0.9) / 2 = 0.925  ← lowest (both above 0.85)
        var card1 = new Card { Id = 1, Front = "Q1", Back = "A1" };
        var card2 = new Card { Id = 2, Front = "Q2", Back = "A2" };
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(new List<Card> { card1, card2 });

        var history = Enumerable.Range(0, 10)
            .Select(_ => new ReviewResult { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Correct })
            .Concat(Enumerable.Range(0, 9)
                .Select(_ => new ReviewResult { CardId = 2, UserId = 1, Outcome = ReviewOutcome.Correct }))
            .Append(new ReviewResult { CardId = 2, UserId = 1, Outcome = ReviewOutcome.Incorrect })
            .ToList();
        _reviewResultRepo.Setup(r => r.GetByUserAndDeckAsync(1, 1)).ReturnsAsync(history);

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.Equal(card2.Id, result!.Id);
    }

    [Fact]
    public async Task GetNextCardAsync_PrioritisesCardsWithNoHistory_AssigningThemScoreOfZero()
    {
        // card1: 3 correct / 5 → has a positive score
        // card2: no history → score = 0.0 → returned first
        var card1 = new Card { Id = 1, Front = "Q1", Back = "A1" };
        var card2 = new Card { Id = 2, Front = "Q2", Back = "A2" };
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(new List<Card> { card1, card2 });

        var history = new List<ReviewResult>
        {
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Correct },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Correct },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Correct },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Incorrect },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Incorrect },
        };
        _reviewResultRepo.Setup(r => r.GetByUserAndDeckAsync(1, 1)).ReturnsAsync(history);

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.Equal(card2.Id, result!.Id);
    }

    [Fact]
    public async Task GetNextCardAsync_HandlesDeckWithSingleCard_ReturningThatCard()
    {
        var card = new Card { Id = 1, Front = "Q", Back = "A" };
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(new List<Card> { card });

        var history = new List<ReviewResult>
        {
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Correct },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Incorrect },
        };
        _reviewResultRepo.Setup(r => r.GetByUserAndDeckAsync(1, 1)).ReturnsAsync(history);

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.NotNull(result);
        Assert.Equal(card.Id, result.Id);
    }

    [Fact]
    public async Task GetNextCardAsync_HandlesDeckWhereAllCardsHaveNeverBeenReviewed_ReturningARandomCard()
    {
        var cards = new List<Card>
        {
            new() { Id = 1, Front = "Q1", Back = "A1" },
            new() { Id = 2, Front = "Q2", Back = "A2" },
            new() { Id = 3, Front = "Q3", Back = "A3" },
        };
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(cards);
        _reviewResultRepo.Setup(r => r.GetByUserAndDeckAsync(1, 1)).ReturnsAsync(new List<ReviewResult>());

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.NotNull(result);
        Assert.Contains(cards, c => c.Id == result.Id);
    }
}
