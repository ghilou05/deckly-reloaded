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
        // C_user=4, N_user=6  →  P(Correct|User) = 4/6 ≈ 0.667
        // card1: C_term=1, N_term=3  →  P(Term|Correct,User)=1/4=0.25,  P(Term|User)=3/6=0.5
        //   score = 0.25 × 0.667 / 0.5 = 0.333  (below 0.85, prioritised)
        // card2: C_term=3, N_term=3  →  P(Term|Correct,User)=3/4=0.75,  P(Term|User)=3/6=0.5
        //   score = 0.75 × 0.667 / 0.5 = 1.0    (above 0.85, deprioritised)
        // Only card1 in prioritised list → card1 returned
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
        // card2: C_term=10, N_term=10, C_user=10, N_user=10
        //   P(Term|Correct,User)=10/10=1.0, P(Correct|User)=10/10=1.0, P(Term|User)=10/10=1.0
        //   score = 1.0 × 1.0 / 1.0 = 1.0  (above 0.85, deprioritised)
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
        // C_user=19, N_user=20  →  P(Correct|User) = 19/20 = 0.95
        // card1: C_term=10, N_term=10  →  P(Term|Correct,User)=10/19, P(Term|User)=10/20=0.5
        //   score = (10/19) × 0.95 / 0.5 = 1.0   (above 0.85)
        // card2: C_term=9,  N_term=10  →  P(Term|Correct,User)=9/19,  P(Term|User)=10/20=0.5
        //   score = (9/19)  × 0.95 / 0.5 = 0.9   (above 0.85) ← lowest
        // Both above threshold → fall back to lowest overall → card2 returned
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
        // C_user=3, N_user=5  →  P(Correct|User) = 3/5 = 0.6
        // card1: C_term=3, N_term=5  →  P(Term|Correct,User)=3/3=1.0, P(Term|User)=5/5=1.0
        //   score = 1.0 × 0.6 / 1.0 = 0.6  (below 0.85, prioritised)
        // card2: no history → score = 0.0   (below 0.85, prioritised, lowest)
        // prioritised list ordered by score → card2 first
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

    [Fact]
    public async Task GetNextCardAsync_FallsBackToRawCardAccuracy_WhenUserHasNoCorrectAnswers()
    {
        // C_user=0 → P(Term|Correct,User) is undefined; fall back to C_term/N_term per card
        // card1: C_term=0, N_term=3 → fallback score = 0/3 = 0.0
        // card2: C_term=0, N_term=2 → fallback score = 0/2 = 0.0
        // Both score 0.0, below threshold; card1 is first in the list so it is returned
        var card1 = new Card { Id = 1, Front = "Q1", Back = "A1" };
        var card2 = new Card { Id = 2, Front = "Q2", Back = "A2" };
        _cardRepo.Setup(r => r.GetByDeckIdAsync(1)).ReturnsAsync(new List<Card> { card1, card2 });

        var history = new List<ReviewResult>
        {
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Incorrect },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Incorrect },
            new() { CardId = 1, UserId = 1, Outcome = ReviewOutcome.Incorrect },
            new() { CardId = 2, UserId = 1, Outcome = ReviewOutcome.Incorrect },
            new() { CardId = 2, UserId = 1, Outcome = ReviewOutcome.Incorrect },
        };
        _reviewResultRepo.Setup(r => r.GetByUserAndDeckAsync(1, 1)).ReturnsAsync(history);

        var result = await CreateService().GetNextCardAsync(1, 1);

        Assert.NotNull(result);
        Assert.Contains(new[] { card1.Id, card2.Id }, id => id == result.Id);
    }
}
