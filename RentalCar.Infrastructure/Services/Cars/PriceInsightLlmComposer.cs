using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.AI.Configuration;
using RentalCar.Infrastructure.AI;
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
                reference_price = ruleAnalysis.ReferencePrice ?? ruleAnalysis.PredictedMidPrice,
                predicted_min = ruleAnalysis.PredictedMinPrice,
                predicted_mid = ruleAnalysis.PredictedMidPrice,
                predicted_max = ruleAnalysis.PredictedMaxPrice,
                difference_percent = ruleAnalysis.DifferencePercent,
                position = ruleAnalysis.PricePositionLabelTr,
                brand = car.CatalogBrand ?? car.Brand,
                model = car.Model,
                year = car.ModelYear,
                km = car.OdometerKm,
                fuel = car.FuelType.GetDisplayName(),
                transmission = car.Transmission.GetDisplayName(),
                condition = car.VehicleCondition.ToString(),
                seller_type = car.SellerType.ToString()
            });

            const string systemPrompt =
                "Sen ikinci el araç fiyat danışmanısın. ÖNEMLİ: Yeni fiyat tahmini yapma, sayıları değiştirme. " +
                "Sadece verilen TEK ilanın yıl, km, ilan fiyatı ve referans/tahmin fiyatını yorumla. " +
                "Başka ilan, benzer araç, piyasa ortalaması veya karşılaştırmalı ilan listesi kullanma veya yazma. " +
                "Yıl ve km farklı olduğu için başka araçlara atıf yapma. JSON dışında metin yazma.";

            const string jsonSchema =
                """{"aciklama":"2-3 cumle","satin_alma_onerisi":"1-2 cumle","olumlu":["madde"],"olumsuz":["madde"],"riskler":["madde"]}""";

            var userPrompt = $"""
                Aşağıdaki TEK ilan verisini yorumla. Fiyat tahmini üretme.
                Kurallar:
                - Sadece bu aracın yıl, km, ilan fiyatı ve referans/tahmin fiyatını kullan.
                - Başka ilan, benzer araç veya piyasa ortalamasından bahsetme.
                - Referans fiyatı model/ML tahmini olarak düşün; başka ilan kıyası değildir.
                Şema: {jsonSchema}
                Veri: {facts}
                """;

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(1));

            var raw = await CallLlmAsync(systemPrompt, userPrompt, timeout.Token);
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
        client.Timeout = TimeSpan.FromSeconds(2);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl.TrimEnd('/')}/chat/completions");
        OpenAiRequestHeaders.Apply(request, _options);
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
