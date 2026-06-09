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

            var totalAttempts = history.Count;
            var totalCorrect = history.Count(r => r.Outcome == ReviewOutcome.Correct);
            var overallAccuracy = (double)totalCorrect / totalAttempts;

            var cardScores = new List<(Card Card, double Score)>();

            foreach (var card in cards)
            {
                var cardHistory = history.Where(r => r.CardId == card.Id).ToList();
                if (!cardHistory.Any())
                {
                    cardScores.Add((card, 0.0));
                    continue;
                }

                var cardAttempts = cardHistory.Count;
                var cardCorrect = cardHistory.Count(r => r.Outcome == ReviewOutcome.Correct);

                var termAccuracy = (double)cardCorrect / cardAttempts;
                var pCorrect = (overallAccuracy + termAccuracy) / 2.0;

                cardScores.Add((card, pCorrect));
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