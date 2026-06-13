# Background

## What is Deckly?

Deckly is a vocabulary learning application. Users create decks of flashcards, study them in sessions, and the app tracks their history to intelligently prioritise the cards they struggle with most.

It supports two deck types:
- **Manual** — the user provides both the word and its translation, designed for obscure or poorly-supported languages
- **Automatic** — the user provides only the word, and the app translates it automatically via the Google Translate API

Study sessions use a Naive Bayes algorithm to decide which card to show next, focusing time on the words with the lowest predicted accuracy rather than cycling through cards randomly.

---

## Where It Came From

I know what it feels like to not be able to communicate with family members due to a language barrier. My family is from the Kabyle region in Algeria, and I've always wanted to learn Tamazight — a native Berber language that isn't well supported by mainstream learning tools like Duolingo.

In my first year of university, I built the original Deckly as a Python desktop application to help with exactly this. It worked — it had a functional Naive Bayes implementation, two study modes, user accounts, and a custom socket-based auth server. But it was limited in scope: hardcoded config, no tests, SQLite only, and a desktop-only UI that nobody else could use.

This version is the rebuild I always wanted to do. The same idea, built properly.

---

## What This Rebuild Improves

| Area | Original | Rebuild |
|---|---|---|
| Language | Python | C# / .NET 9 |
| Database | SQLite (local file) | Azure SQL |
| Auth | SHA256 + custom socket server | BCrypt + JWT |
| Architecture | Single-file scripts | Clean architecture, repository pattern |
| Testing | None | xUnit, Moq, EF InMemory |
| Deployment | Desktop only | Cloud-deployed REST API + React frontend |
| CI/CD | None | GitHub Actions pipeline |
| Config | Hardcoded | Environment variables, gitignored secrets |

---

## What I'd Build Next

**Text entry study mode** — the original had a mode where you type the translation rather than self-reporting correct/incorrect. This is more rigorous and more effective for learning. The API already supports it via the review submission endpoint — it just needs a frontend implementation.

**Full Naive Bayes implementation** — the current algorithm is a simplified version. A properly trained Naive Bayes classifier combined with the SM-2 spaced repetition algorithm (used by Anki) would significantly improve card prioritisation accuracy.

**Deck sharing** — allow users to publish decks publicly so others can clone and study from them. Particularly useful for less-documented languages where good vocabulary lists are hard to find.

**Analytics dashboard** — the `ReviewResults` table stores every study attempt with a timestamp and outcome. This data could power accuracy trend charts, streak tracking, per-deck difficulty ratings, and predicted time-to-fluency estimates.

**Official Google Cloud Translate API** — the current translation implementation uses a free unofficial wrapper. A production version would use the official Google Cloud Translation API with a proper API key, usage limits, and error handling.

**Mobile app** — the original had an incomplete Kivy mobile port. A proper React Native version sharing the same backend would be the natural next step.

**Staging environment** — currently the pipeline deploys directly to production on every push to `main`. A `staging` branch deploying to a separate Azure App Service would allow changes to be verified in a production-like environment before going live.
