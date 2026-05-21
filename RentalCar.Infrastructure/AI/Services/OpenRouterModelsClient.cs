using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.AI.Configuration;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.Contracts.AI;

namespace RentalCar.Infrastructure.AI.Services;

public sealed class OpenRouterModelsClient : IOpenRouterModelsClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly OpenRouterOptions _options;
    private readonly ILogger<OpenRouterModelsClient> _logger;

    public OpenRouterModelsClient(
        IHttpClientFactory httpClientFactory,
        IOptions<OpenRouterOptions> options,
        ILogger<OpenRouterModelsClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey);

    public async Task<IReadOnlyList<LlmModelInfo>> ListFreeTextModelsAsync(CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            return Array.Empty<LlmModelInfo>();

        var client = _httpClientFactory.CreateClient(nameof(OpenRouterModelsClient));
        client.Timeout = TimeSpan.FromSeconds(30);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{_options.BaseUrl.TrimEnd('/')}/models?output_modalities=text");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Headers.TryAddWithoutValidation("HTTP-Referer", _options.SiteUrl);
        request.Headers.TryAddWithoutValidation("X-Title", _options.AppName);

        using var response = await client.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("OpenRouter models list failed: {Status} {Body}", (int)response.StatusCode, body.Length > 300 ? body[..300] : body);
            return Array.Empty<LlmModelInfo>();
        }

        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            return Array.Empty<LlmModelInfo>();

        var list = new List<LlmModelInfo>();
        foreach (var item in data.EnumerateArray())
        {
            if (!item.TryGetProperty("id", out var idEl) || idEl.ValueKind != JsonValueKind.String)
                continue;

            var id = idEl.GetString() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(id))
                continue;

            if (!IsFreeModel(item, id))
                continue;

            if (!HasTextOutput(item))
                continue;

            var name = item.TryGetProperty("name", out var nameEl) && nameEl.ValueKind == JsonValueKind.String
                ? nameEl.GetString() ?? id
                : id;

            var supportsTools = item.TryGetProperty("supported_parameters", out var sp)
                && sp.ValueKind == JsonValueKind.Array
                && sp.EnumerateArray().Any(p => p.ValueKind == JsonValueKind.String && p.GetString() == "tools");

            int? ctx = null;
            if (item.TryGetProperty("context_length", out var ctxEl) && ctxEl.ValueKind == JsonValueKind.Number)
                ctx = ctxEl.GetInt32();

            list.Add(new LlmModelInfo
            {
                Provider = "OpenRouter",
                ModelId = id,
                DisplayName = name,
                IsFree = true,
                SupportsTools = supportsTools,
                ContextLength = ctx
            });
        }

        return list
            .OrderBy(m => m.ModelId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool IsFreeModel(JsonElement item, string id)
    {
        if (id.Contains(":free", StringComparison.OrdinalIgnoreCase))
            return true;

        if (!item.TryGetProperty("pricing", out var pricing))
            return false;

        return ParsePrice(pricing, "prompt") == 0m && ParsePrice(pricing, "completion") == 0m;
    }

    private static bool HasTextOutput(JsonElement item)
    {
        if (!item.TryGetProperty("architecture", out var arch))
            return true;

        if (arch.TryGetProperty("output_modalities", out var mods) && mods.ValueKind == JsonValueKind.Array)
            return mods.EnumerateArray().Any(m => m.ValueKind == JsonValueKind.String && m.GetString() == "text");

        return true;
    }

    private static decimal ParsePrice(JsonElement pricing, string key)
    {
        if (!pricing.TryGetProperty(key, out var el))
            return decimal.MaxValue;

        if (el.ValueKind == JsonValueKind.Number)
            return el.GetDecimal();

        if (el.ValueKind == JsonValueKind.String && decimal.TryParse(el.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var d))
            return d;

        return decimal.MaxValue;
    }
}
