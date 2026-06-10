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
public class CardsController : ControllerBase
{
    private readonly ICardRepository _cardRepository;
    private readonly IDeckRepository _deckRepository;
    private readonly ITranslationService _translationService;

    public CardsController(ICardRepository cardRepository, IDeckRepository deckRepository, ITranslationService translationService)
    {
        _cardRepository = cardRepository;
        _deckRepository = deckRepository;
        _translationService = translationService;
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static CardResponseDto MapToDto(Card card) => new CardResponseDto
    {
        Id = card.Id,
        Front = card.Front,
        Back = card.Back,
        DeckId = card.DeckId,
        IntervalDays = card.IntervalDays,
        NextReviewDate = card.NextReviewDate,
        ReviewCount = card.ReviewCount
    };

    [HttpGet("deck/{deckId}")]
    public async Task<IActionResult> GetByDeckId(int deckId)
    {
        var deck = await _deckRepository.GetByIdAsync(deckId, GetUserId());
        if (deck is null) return NotFound();
        var cards = await _cardRepository.GetByDeckIdAsync(deckId);
        return Ok(cards.Select(MapToDto));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var card = await _cardRepository.GetByIdAsync(id);
        if (card is null) return NotFound();
        return Ok(MapToDto(card));
    }

    [HttpGet("deck/{deckId}/due")]
    public async Task<IActionResult> GetDueCards(int deckId)
    {
        var deck = await _deckRepository.GetByIdAsync(deckId, GetUserId());
        if (deck is null) return NotFound();
        var cards = await _cardRepository.GetDueCardsAsync(deckId);
        return Ok(cards.Select(MapToDto));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCardDto dto)
    {
        var deck = await _deckRepository.GetByIdAsync(dto.DeckId, GetUserId());
        if (deck is null) return NotFound();

        var back = dto.Back;

        if (deck.IsAutomatic)
        {
            if (string.IsNullOrWhiteSpace(dto.Front))
                return BadRequest("Front is required for automatic translation.");
            back = await _translationService.TranslateAsync(dto.Front, deck.SourceLanguage, deck.Language);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(dto.Back))
                return BadRequest("Back is required for manual decks.");
        }

        var card = new Card
        {
            Front = dto.Front,
            Back = back!,
            DeckId = dto.DeckId
        };

        var created = await _cardRepository.CreateAsync(card);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, MapToDto(created));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var card = await _cardRepository.GetByIdAsync(id);
        if (card is null) return NotFound();
        var deck = await _deckRepository.GetByIdAsync(card.DeckId, GetUserId());
        if (deck is null) return Forbid();
        var deleted = await _cardRepository.DeleteAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }
}