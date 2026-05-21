using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.AI.Configuration;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Extensions;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class PriceInsightLlmComposer : IPriceInsightLlmComposer
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly OpenAiOptions _options;
    private readonly ILogger<PriceInsightLlmComposer> _logger;

    public PriceInsightLlmComposer(
        IHttpClientFactory httpClientFactory,
        IOptions<OpenAiOptions> options,
        ILogger<PriceInsightLlmComposer> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
        IsConfigured = !string.IsNullOrWhiteSpace(_options.ApiKey);
    }

    public bool IsConfigured { get; }

    public async Task<PriceInsightLlmLayer?> TryComposeAsync(
        Car car,
        CarPriceInsightResult ruleAnalysis,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            return null;

        try
        {
            var facts = JsonSerializer.Serialize(new
            {
                listed_price = ruleAnalysis.ListedPrice,
                market_average = ruleAnalysis.MarketAveragePrice,
                market_median = ruleAnalysis.MarketMedianPrice,
                reference_price = ruleAnalysis.ReferencePrice,
                difference_percent = ruleAnalysis.DifferencePercent,
                position = ruleAnalysis.PricePositionLabelTr,
                comparable_count = ruleAnalysis.ComparableCarsCount,
                brand = car.CatalogBrand ?? car.Brand,
                model = car.Model,
                year = car.ModelYear,
                km = car.OdometerKm,
                fuel = car.FuelType.GetDisplayName(),
                transmission = car.Transmission.GetDisplayName()
            });

            const string systemPrompt =
                "Sen ikinci el araç fiyat danışmanısın. ÖNEMLİ: Yeni fiyat tahmini yapma, sayıları değiştirme. " +
                "Sana verilen sayısal piyasa analizini Türkçe yorumla. JSON dışında metin yazma.";

            const string jsonSchema =
                """{"aciklama":"2-3 cumle","satin_alma_onerisi":"1-2 cumle","olumlu":["madde"],"olumsuz":["madde"],"riskler":["madde"]}""";

            var userPrompt = $"""
                Aşağıdaki sayısal analizi yorumla. Fiyat tahmini üretme.
                Şema: {jsonSchema}
                Veri: {facts}
                """;

            var raw = await CallLlmAsync(systemPrompt, userPrompt, cancellationToken);
            if (string.IsNullOrWhiteSpace(raw))
                return null;

            using var doc = JsonDocument.Parse(ExtractJson(raw));
            var root = doc.RootElement;

            return new PriceInsightLlmLayer
            {
                UsedLlm = true,
                Explanation = ReadString(root, "aciklama"),
                PurchaseAdvice = ReadString(root, "satin_alma_onerisi"),
                PositiveFactors = ReadStringArray(root, "olumlu"),
                NegativeFactors = ReadStringArray(root, "olumsuz"),
                Risks = ReadStringArray(root, "riskler")
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Price insight LLM compose failed for car {CarId}", car.Id);
            return null;
        }
    }

    private async Task<string?> CallLlmAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken)
    {
        var payload = new
        {
            model = _options.Model,
            temperature = 0.25,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(Math.Max(10, _options.TimeoutSeconds));
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl.TrimEnd('/')}/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
    }

    private static string ExtractJson(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        return start >= 0 && end > start ? text[start..(end + 1)] : text;
    }

    private static string ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String
            ? (el.GetString() ?? string.Empty).Trim()
            : string.Empty;

    private static IReadOnlyList<string> ReadStringArray(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array)
            return Array.Empty<string>();
        return arr.EnumerateArray()
            .Select(x => x.GetString())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x!.Trim())
            .ToList();
    }
}
