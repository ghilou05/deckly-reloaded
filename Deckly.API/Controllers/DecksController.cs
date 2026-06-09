using Deckly.API.DTOs;
using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Deckly.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DecksController : ControllerBase
    {
        private readonly IDeckRepository _deckRepository;

        public DecksController(IDeckRepository deckRepository)
        {
            _deckRepository = deckRepository;
        }

        private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var decks = await _deckRepository.GetAllAsync(GetUserId());
            return Ok(decks);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var deck = await _deckRepository.GetByIdAsync(id, GetUserId());
            if (deck is null) return NotFound();
            return Ok(deck);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateDeckDto dto)
        {
            var deck = new Deck
            {
                Name = dto.Name,
                Description = dto.Description,
                IsAutomatic = dto.IsAutomatic,
                Language = dto.Language,
                SourceLanguage = dto.SourceLanguage,
                UserId = GetUserId()
            };
            var created = await _deckRepository.CreateAsync(deck);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        } 

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] CreateDeckDto dto)
        {
            var deck = new Deck
            {
                Id = id,
                Name = dto.Name,
                Description = dto.Description,
                IsAutomatic = dto.IsAutomatic,
                Language = dto.Language,
                SourceLanguage = dto.SourceLanguage,
                UserId = GetUserId()
            };
            var updated = _deckRepository.UpdateAsync(deck);
            if (updated is null) return NotFound();
            return Ok(updated);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _deckRepository.DeleteAsync(id, GetUserId());
            if (!deleted) return NotFound();
            return NoContent();
        }
    } 
}