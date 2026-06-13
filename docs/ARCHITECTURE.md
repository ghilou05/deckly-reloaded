# Architecture

## Solution Structure

The solution is split into two projects: `Deckly.API` and `Deckly.Infrastructure`.

**Deckly.Infrastructure** has no knowledge of HTTP. It defines the domain models, interfaces, and implementations for data access and business logic. It could be reused by a completely different type of application — a CLI tool, a background worker, a desktop app — without any changes.

**Deckly.API** handles HTTP concerns only: routing, request validation, and response formatting. It depends on Infrastructure, but Infrastructure never depends on it.

This separation means the two layers can evolve independently. Changing a database query doesn't require touching a controller. Adding a new endpoint doesn't require touching the database layer.

---

## Repository Pattern

Controllers depend on repository *interfaces*, not concrete implementations:

```csharp
public class DecksController : ControllerBase
{
    private readonly IDeckRepository _deckRepository;

    public DecksController(IDeckRepository deckRepository)
    {
        _deckRepository = deckRepository;
    }
}
```

`IDeckRepository` is registered in `Program.cs` mapped to `DeckRepository`. The controller has no idea how the data is fetched — only that it can be.

This means:
- The database can be swapped by writing a new implementation and changing one line in `Program.cs`
- Unit tests can mock the interface without touching a real database
- Business logic is fully testable in isolation

---

## DTOs

Raw database models are never returned directly from the API. Dedicated request DTOs and response DTOs are used instead.

For example, `POST /api/decks` accepts a `CreateDeckDto` (just the fields the user provides), and returns a `DeckResponseDto` (a clean, flat representation with no circular references).

This:
- Prevents circular reference issues from EF Core navigation properties (`Deck → Cards → Deck → ...`)
- Decouples the API contract from the database schema — the database can change without breaking API consumers
- Gives explicit control over what data is exposed

---

## Async Throughout

Every repository method and service call is async (`Task<T>`):

```csharp
Task<IEnumerable<Deck>> GetAllAsync(int userId);
Task<Deck?> GetByIdAsync(int id, int userId);
Task<Deck> CreateAsync(Deck deck);
```

This ensures the API never blocks a thread while waiting for a database response. Under load, a synchronous API exhausts its thread pool quickly — an async API handles far more concurrent requests with the same resources.

---

## Naive Bayes Card Prioritisation

Cards are not shown randomly. The `NaiveBayesService` calculates a predicted probability of a correct answer for each card:

```
P(Correct | User, Term) = (P(Correct | User) + P(Correct | Term)) / 2
```

Where:
- **P(Correct | User)** — the user's overall accuracy across all cards
- **P(Correct | Term)** — the user's accuracy specifically for this card

Cards above a 0.85 (85%) threshold are deprioritised — you already know them well enough. Cards below the threshold are shown first, ordered by lowest predicted score.

Every study attempt is stored in the `ReviewResults` table, which powers this algorithm. This data could also support richer analytics in future — accuracy trends, streak data, per-deck difficulty ratings.

A more sophisticated implementation would use a full SM-2 spaced repetition algorithm combined with a properly trained Naive Bayes classifier. The current version is a deliberate starting point — the architecture supports the upgrade without any structural changes.

---

## JWT Authentication

Authentication uses JWT (JSON Web Tokens) rather than server-side sessions. The server issues a signed token on login which the client stores and attaches to every subsequent request. The server verifies the signature on each request — no session state is stored server-side.

This makes the API stateless and horizontally scalable. Multiple instances of the API can run behind a load balancer without needing shared session storage.

Passwords are hashed using BCrypt before storage. The original Python version used SHA256 — BCrypt is significantly more resistant to brute force attacks due to its intentionally slow hashing algorithm.

---

## Async Review Processing

When a review result is submitted, the card schedule update (recalculating the next review date based on the spaced repetition algorithm) is processed asynchronously:

```csharp
await _reviewResultRepository.CreateAsync(reviewResult);
_ = Task.Run(async () => await UpdateCardScheduleAsync(card, dto.Outcome));
return Accepted(new { nextCard });
```

The review result is saved immediately and the API returns `202 Accepted` with the next card to study. The schedule update happens in the background. This keeps the study flow responsive — the user sees the next card immediately without waiting for the scoring calculation.

---

## Translation Service

Automatic decks use the `TranslationService` to translate card fronts on creation. The user specifies both a source and target language when creating the deck — this avoids the inaccuracies of automatic language detection, particularly for shorter words or less common languages.

The service wraps the Google Translate API. For production use, the official Google Cloud Translate API would replace the current free implementation.
