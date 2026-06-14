using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Deckly.Infrastructure.Interfaces;

namespace Deckly.Infrastructure.Services
{
    public class TranslationService : ITranslationService
    {
        private readonly HttpClient _httpClient;

        private static readonly Dictionary<string, string> LanguageCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["English"] = "en",
            ["French"] = "fr",
            ["Spanish"] = "es",
            ["German"] = "de",
            ["Italian"] = "it",
            ["Portuguese"] = "pt",
            ["Dutch"] = "nl",
            ["Russian"] = "ru",
            ["Chinese"] = "zh",
            ["Japanese"] = "ja",
            ["Korean"] = "ko",
            ["Arabic"] = "ar",
            ["Polish"] = "pl",
            ["Turkish"] = "tr",
            ["Swedish"] = "sv",
            ["Norwegian"] = "no",
            ["Danish"] = "da",
            ["Finnish"] = "fi",
            ["Greek"] = "el",
            ["Hebrew"] = "he",
            ["Hindi"] = "hi",
            ["Czech"] = "cs",
            ["Romanian"] = "ro",
            ["Hungarian"] = "hu",
            ["Ukrainian"] = "uk",
        };

        public TranslationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<string> TranslateAsync(string text, string sourceLanguage, string targetLanguage)
        {
            if (!LanguageCodes.TryGetValue(sourceLanguage, out var from))
                throw new ArgumentException($"Unsupported language: {sourceLanguage}");

            if (!LanguageCodes.TryGetValue(targetLanguage, out var to))
                throw new ArgumentException($"Unsupported language: {targetLanguage}");

            var url = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(text)}&langpair={from}|{to}";
            var response = await _httpClient.GetFromJsonAsync<MyMemoryResponse>(url);

            if (response?.ResponseData?.TranslatedText is null)
                throw new InvalidOperationException("Translation failed: no response from MyMemory.");

            return response.ResponseData.TranslatedText;
        }

        private sealed class MyMemoryResponse
        {
            [JsonPropertyName("responseData")]
            public ResponseData? ResponseData { get; set; }
        }

        private sealed class ResponseData
        {
            [JsonPropertyName("translatedText")]
            public string? TranslatedText { get; set; }
        }
    }
}
