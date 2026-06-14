using Deckly.API.DTOs;
using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Deckly.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReviewsController : ControllerBase
{
    private readonly IReviewResultRepository _reviewResultRepository;
    private readonly ICardRepository _cardRepository;
    private readonly IDeckRepository _deckRepository;
    private readonly INaiveBayesService _naiveBayesService;

    public ReviewsController(
        IReviewResultRepository reviewResultRepository,
        ICardRepository cardRepository,
        IDeckRepository deckRepository,
        INaiveBayesService naiveBayesService)
    {
        _reviewResultRepository = reviewResultRepository;
        _cardRepository = cardRepository;
        _deckRepository = deckRepository;
        _naiveBayesService = naiveBayesService;
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<IActionResult> SubmitReview([FromBody] SubmitReviewDto dto)
    {
        var card = await _cardRepository.GetByIdAsync(dto.CardId);
        if (card is null) return NotFound();

        var deck = await _deckRepository.GetByIdAsync(card.DeckId, GetUserId());
        if (deck is null) return Forbid();

        var reviewResult = new ReviewResult
        {
            CardId = dto.CardId,
            UserId = GetUserId(),
            Outcome = dto.Outcome,
            ReviewedAt = DateTime.UtcNow
        };

        await _reviewResultRepository.CreateAsync(reviewResult);
        await UpdateCardScheduleAsync(card, dto.Outcome);

        var nextCard = await _naiveBayesService.GetNextCardAsync(card.DeckId, GetUserId());

        return Accepted(nextCard is null ? null : new CardResponseDto
        {
            Id = nextCard.Id,
            Front = nextCard.Front,
            Back = nextCard.Back,
            DeckId = nextCard.DeckId,
            IntervalDays = nextCard.IntervalDays,
            NextReviewDate = nextCard.NextReviewDate,
            ReviewCount = nextCard.ReviewCount
        });
    }

    [HttpGet("deck/{deckId}/next")]
    public async Task<IActionResult> GetNextCard(int deckId)
    {
        var deck = await _deckRepository.GetByIdAsync(deckId, GetUserId());
        if (deck is null) return NotFound();

        var nextCard = await _naiveBayesService.GetNextCardAsync(deckId, GetUserId());
        if (nextCard is null) return NotFound("No cards in this deck.");

        return Ok(new CardResponseDto
        {
            Id = nextCard.Id,
            Front = nextCard.Front,
            Back = nextCard.Back,
            DeckId = nextCard.DeckId,
            IntervalDays = nextCard.IntervalDays,
            NextReviewDate = nextCard.NextReviewDate,
            ReviewCount = nextCard.ReviewCount
        });
    }

    [HttpGet("card/{cardId}")]
    public async Task<IActionResult> GetByCardId(int cardId)
    {
        var card = await _cardRepository.GetByIdAsync(cardId);
        if (card is null) return NotFound();

        var deck = await _deckRepository.GetByIdAsync(card.DeckId, GetUserId());
        if (deck is null) return Forbid();

        var results = await _reviewResultRepository.GetByCardIdAsync(cardId);
        return Ok(results.Select(r => new ReviewResultResponseDto
        {
            Id = r.Id,
            CardId = r.CardId,
            UserId = r.UserId,
            Outcome = r.Outcome,
            ReviewedAt = r.ReviewedAt
        }));
    }

    private async Task UpdateCardScheduleAsync(Card card, ReviewOutcome outcome)
    {
        if (outcome == ReviewOutcome.Correct)
            card.IntervalDays *= 2;
        else
            card.IntervalDays = 1;

        card.NextReviewDate = DateTime.UtcNow.AddDays(card.IntervalDays);
        card.ReviewCount++;
        await _cardRepository.UpdateAsync(card);
    }
}