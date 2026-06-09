using Deckly.Infrastructure.Interfaces;
using GoogleTranslateFreeApi;

namespace Deckly.Infrastructure.Services
{
    public class TranslationService : ITranslationService
    {
        private readonly GoogleTranslator _translator = new GoogleTranslator();

        public async Task<string> TranslateAsync(string text, string sourceLanguage, string targetLanguage)
        {
            var from = GoogleTranslator.GetLanguageByName(sourceLanguage)
                ?? throw new ArgumentException($"Unsupported language: {sourceLanguage}");

            var to = GoogleTranslator.GetLanguageByName(targetLanguage)
                ?? throw new ArgumentException($"Unsupported language: {targetLanguage}");

            var result = await _translator.TranslateLiteAsync(text, from, to);
            return result.MergedTranslation;
        }
    }
}