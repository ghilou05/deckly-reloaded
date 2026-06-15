using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;

namespace Deckly.Infrastructure.Services
{
    public class NaiveBayesService : INaiveBayesService
    {
        private readonly ICardRepository _cardRepository;
        private readonly IReviewResultRepository _reviewResultRepository;
        private const double DeprioritisationThreshold = 0.85;

        public NaiveBayesService(ICardRepository cardRepository, IReviewResultRepository reviewResultRepository)
        {
            _cardRepository = cardRepository;
            _reviewResultRepository = reviewResultRepository;
        }

        public async Task<Card?> GetNextCardAsync(int deckId, int userId)
        {
            var cards = (await _cardRepository.GetByDeckIdAsync(deckId)).ToList();
            if (!cards.Any()) return null;

            var history = (await _reviewResultRepository.GetByUserAndDeckAsync(userId, deckId)).ToList();

            if (!history.Any()) return cards[new Random().Next(cards.Count)];

            // N_user: total attempts across all cards (correct + incorrect)
            var nUser = history.Count;
            // C_user: total correct attempts across all cards
            var cUser = history.Count(r => r.Outcome == ReviewOutcome.Correct);

            // P(Correct|User) = C_user / N_user
            var pCorrectGivenUser = (double)cUser / nUser;

            var cardScores = new List<(Card Card, double Score)>();

            foreach (var card in cards)
            {
                var cardHistory = history.Where(r => r.CardId == card.Id).ToList();
                if (!cardHistory.Any())
                {
                    cardScores.Add((card, 0.0));
                    continue;
                }

                // N_term: total attempts for this card (correct + incorrect)
                var nTerm = cardHistory.Count;
                // C_term: total correct attempts for this card
                var cTerm = cardHistory.Count(r => r.Outcome == ReviewOutcome.Correct);

                // If the user has never answered anything correctly we cannot compute
                // P(Term|Correct, User), so fall back to the raw card accuracy.
                if (cUser == 0)
                {
                    cardScores.Add((card, (double)cTerm / nTerm));
                    continue;
                }

                // P(Term|Correct, User) = C_term / C_user
                // Probability that this card was the one answered, given the answer was correct
                var pTermGivenCorrectAndUser = (double)cTerm / cUser;

                // P(Term|User) = N_term / N_user
                // Probability that this card was attempted, across all of the user's attempts
                var pTermGivenUser = (double)nTerm / nUser;

                // Bayes: P(Correct|Term, User) = P(Term|Correct, User) * P(Correct|User) / P(Term|User)
                var pCorrectGivenTermAndUser = (pTermGivenCorrectAndUser * pCorrectGivenUser) / pTermGivenUser;

                cardScores.Add((card, pCorrectGivenTermAndUser));
            }

            var prioritised = cardScores
                .Where(cs => cs.Score < DeprioritisationThreshold)
                .OrderBy(cs => cs.Score)
                .Select(cs => cs.Card)
                .ToList();
            
            if (!prioritised.Any()) 
                return cardScores.OrderBy(cs => cs.Score).First().Card;

            return prioritised.First();
        }
    }
}