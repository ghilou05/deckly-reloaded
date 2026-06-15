# Architecture

## Solution Structure

The solution is split into two projects: `Deckly.API` and `Deckly.Infrastructure`.

**Deckly.Infrastructure** defines the domain models, interfaces, and implementations for data access and business logic. It is kept separate from the API layer so that each layer has a single responsibility — Deckly.API handles routing and request/response formatting, while Deckly.Infrastructure handles data access and business logic. This separation makes each layer independently testable and means changes to one layer don't ripple into the other.

Deckly.API is the entry point of the application. It handles routing, request validation, response formatting, and defines the DTOs that shape the API contract. It depends on Infrastructure to fulfil requests, but Infrastructure never depends on it.

This separation ensures each layer has a clear responsibility. Controllers stay thin — they handle HTTP requests, call the appropriate service or repository, and return a response. Data access logic stays in Infrastructure. When requirements change, you know exactly where to look and what to touch.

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
- The concrete implementation can be swapped out without touching the controllers 
- Unit tests can mock the interface without touching a real database
- Controllers remain thin and focused on HTTP concerns, with data access logic cleanly separated into the repository layer

---

## DTOs

Raw database models are never returned directly from the API. Dedicated request DTOs and response DTOs are used instead.

For example, `POST /api/decks` accepts a `CreateDeckDto` (just the fields the user provides), and returns a `DeckResponseDto` (a clean, flat representation with no circular references).

This:
- Prevents circular reference issues from EF Core navigation properties (`Deck → Cards → Deck → ...`)
- Provides a stable API contract — adding new columns to the database doesn't automatically change what the API returns, since the DTO only maps what it explicitly defines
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

Cards are not shown randomly. The `NaiveBayesService` calculates a predicted probability of a correct answer for each card using Bayes' theorem:

```
P(Correct | Term, User) = P(Term | Correct, User) × P(Correct | User)
                          ─────────────────────────────────────────────
                                       P(Term | User)
```

Where:
- **C_term** — number of correct attempts for this card
- **C_user** — number of correct attempts across all cards
- **N_term** — total attempts for this card (correct + incorrect)
- **N_user** — total attempts across all cards (correct + incorrect)

And the three factors are:

| Factor | Formula | Meaning |
|--------|---------|---------|
| P(Correct \| User) | C_user / N_user | The user's overall accuracy |
| P(Term \| Correct, User) | C_term / C_user | Fraction of the user's correct answers attributed to this card |
| P(Term \| User) | N_term / N_user | Fraction of the user's total attempts attributed to this card |

Cards above a 0.85 (85%) threshold are deprioritised — you already know them well enough. Cards below the threshold are shown first, ordered by lowest predicted score.

Every study attempt is stored in the `ReviewResults` table, which powers this algorithm. This data could also support richer analytics in future — accuracy trends, streak data, per-deck difficulty ratings.

---

## JWT Authentication

Authentication uses JWT (JSON Web Tokens) rather than server-side sessions. The server issues a signed token on login which the client stores and attaches to every subsequent request. The server verifies the signature on each request — no session state is stored server-side.

JWT makes the API stateless, no session data is stored server-side. Each request is self-contained, carrying everything needed to authenticate the user in the token itself. This is a deliberate architectural choice that would support horizontal scaling in future, since multiple API instances could verify tokens independently without needing shared session storage.

Passwords are hashed using BCrypt before storage. The original Python version used SHA256 — BCrypt is significantly more resistant to brute force attacks due to its intentionally slow hashing algorithm.

---

## Async Review Processing

When a review result is submitted, the API saves the result, updates the card schedule, then fetches the next card via the Naive Bayes service — all before returning a response. The endpoint returns 202 Accepted with the next card to study, signalling to the client that the review has been processed and study can continue immediately.
---

## Translation Service

Automatic decks use the `TranslationService` to translate card fronts on creation. The user specifies both a source and target language when creating the deck — this avoids the inaccuracies of automatic language detection, particularly for shorter words or less common languages.

The service wraps the MyMemory translation API, a free REST-based translation service. For production use, the official Google Cloud Translation API would provide higher accuracy, better language support, and more reliable rate limits.