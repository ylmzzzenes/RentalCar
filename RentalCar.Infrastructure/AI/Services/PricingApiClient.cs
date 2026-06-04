using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RentalCar.Application.Dtos.AI;

namespace RentalCar.Infrastructure.AI.Services;

public class PricingApiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<PricingApiClient> _logger;

    public PricingApiClient(HttpClient http, ILogger<PricingApiClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<PredictResponseDto> PredictAsync(PredictRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Calling AI pricing service.");
        var response = await _http.PostAsJsonAsync("/predict", request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Tahmin API hatası: {(int)response.StatusCode} - {body}");

        return ParsePredictResponse(body);
    }

    private static PredictResponseDto ParsePredictResponse(string body)
    {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        if (root.TryGetProperty("prediction", out var predictionNode)
            && predictionNode.ValueKind == JsonValueKind.Object)
        {
            var predicted = ReadDecimal(predictionNode, "predicted_price");
            var low = ReadDecimal(predictionNode, "lower_bound");
            var high = ReadDecimal(predictionNode, "upper_bound");

            return new PredictResponseDto
            {
                Prediction = predicted,
                Mid = predicted,
                Low = low,
                High = high
            };
        }

        var flatPrediction = ReadDecimal(root, "prediction");
        var mid = ReadDecimal(root, "mid") ?? flatPrediction;

        if (mid is null)
            throw new InvalidOperationException("Tahmin API geçerli fiyat yanıtı döndürmedi.");

        return new PredictResponseDto
        {
            Prediction = flatPrediction ?? mid,
            Mid = mid,
            Low = ReadDecimal(root, "low") ?? ReadDecimal(root, "lower_bound"),
            High = ReadDecimal(root, "high") ?? ReadDecimal(root, "upper_bound")
        };
    }

    private static decimal? ReadDecimal(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetDecimal(out var number) => number,
            JsonValueKind.String when decimal.TryParse(value.GetString(), out var number) => number,
            _ => null
        };
    }
}
