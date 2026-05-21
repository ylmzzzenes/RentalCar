using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.AI.Configuration;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.Contracts.AI;

namespace RentalCar.Infrastructure.AI.Services;

public sealed class LlmModelBenchmarkService : ILlmModelBenchmarkService
{
    private readonly OpenRouterOptions _openRouter;
    private readonly OpenAiOptions _groq;
    private readonly IOpenRouterModelsClient _openRouterModels;
    private readonly LlmChatCompletionClient _chat;
    private readonly ILogger<LlmModelBenchmarkService> _logger;

    private static readonly (string Key, string TitleTr, string System, string User, Func<string?, int> Score)[] Scenarios =
    [
        (
            "price_insight",
            "Fiyat zekâsı (JSON)",
            "Sen ikinci el araç fiyat danışmanısın. Yeni fiyat tahmini yapma. Sadece verilen sayıları Türkçe yorumla. JSON dışında metin yazma.",
            """
            Şema: {"aciklama":"2-3 cumle","satin_alma_onerisi":"1-2 cumle","olumlu":["madde"],"olumsuz":["madde"],"riskler":["madde"]}
            Veri: {"listed_price":850000,"market_average":820000,"difference_percent":3.7,"position":"Piyasa üstü","brand":"Toyota","model":"Corolla","year":2018,"km":95000,"fuel":"Benzin","transmission":"Otomatik"}
            """,
            ScorePriceInsightJson
        ),
        (
            "listing_blurb",
            "İlan özeti (TR)",
            "Sen Türkiye'deki ikinci el araç ilan editörüsün. Kısa, satış odaklı, Türkçe metin yaz.",
            "2018 Toyota Corolla 1.6 benzin otomatik, 95.000 km, İstanbul, fiyat 850.000 TL. Tek paragraf ilan özeti yaz (max 120 kelime).",
            ScoreListingBlurb
        ),
        (
            "search_intent",
            "Arama niyeti",
            "Sen araç ilan platformu asistanısın. Kullanıcı isteğini tek cümlede özetle; hangi filtrelerin uygulanacağını söyle.",
            "Kullanıcı: İstanbul'da dizel SUV, max 1.2 milyon, otomatik vites.",
            ScoreSearchIntent
        )
    ];

    public LlmModelBenchmarkService(
        IOptions<OpenRouterOptions> openRouter,
        IOptions<OpenAiOptions> groq,
        IOpenRouterModelsClient openRouterModels,
        LlmChatCompletionClient chat,
        ILogger<LlmModelBenchmarkService> logger)
    {
        _openRouter = openRouter.Value;
        _groq = groq.Value;
        _openRouterModels = openRouterModels;
        _chat = chat;
        _logger = logger;
    }

    public Task<IReadOnlyList<LlmModelInfo>> ListOpenRouterFreeModelsAsync(CancellationToken cancellationToken = default)
        => _openRouterModels.ListFreeTextModelsAsync(cancellationToken);

    public async Task<LlmBenchmarkReport> RunComparisonAsync(
        int? maxFreeModels = null,
        IReadOnlyList<string>? onlyModelIds = null,
        CancellationToken cancellationToken = default)
    {
        var started = DateTime.UtcNow;
        var warnings = new List<string>();

        if (string.IsNullOrWhiteSpace(_groq.ApiKey))
            warnings.Add("Groq (mevcut) API anahtarı yok — baseline atlanacak.");

        if (!_openRouterModels.IsConfigured)
            warnings.Add("OpenRouter API anahtarı yok — ücretsiz modeller test edilemeyecek.");

        var freeModels = await _openRouterModels.ListFreeTextModelsAsync(cancellationToken);
        if (onlyModelIds is { Count: > 0 })
        {
            var set = new HashSet<string>(onlyModelIds, StringComparer.OrdinalIgnoreCase);
            freeModels = freeModels.Where(m => set.Contains(m.ModelId)).ToList();
        }

        var cap = maxFreeModels ?? _openRouter.MaxFreeModelsPerRun;
        if (freeModels.Count > cap)
        {
            freeModels = freeModels.Take(cap).ToList();
            warnings.Add($"Ücretsiz model sayısı {cap} ile sınırlandı (OpenRouter:MaxFreeModelsPerRun).");
        }

        var targets = new List<(string Provider, string ModelId, string DisplayName, bool Baseline, bool Free)>();

        if (!string.IsNullOrWhiteSpace(_groq.ApiKey))
        {
            targets.Add(("Groq (mevcut)", _groq.Model, _groq.Model, true, false));
        }

        foreach (var m in freeModels)
            targets.Add((m.Provider, m.ModelId, m.DisplayName, false, true));

        var rows = new List<LlmModelBenchmarkRow>();

        foreach (var target in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var scenarioResults = new List<LlmBenchmarkScenarioResult>();
            foreach (var scenario in Scenarios)
            {
                var result = await RunScenarioAsync(target, scenario, cancellationToken);
                scenarioResults.Add(result);

                if (target.Free && _openRouter.DelayBetweenModelsMs > 0)
                    await Task.Delay(_openRouter.DelayBetweenModelsMs, cancellationToken);
            }

            rows.Add(new LlmModelBenchmarkRow
            {
                Provider = target.Provider,
                ModelId = target.ModelId,
                DisplayName = target.DisplayName,
                IsBaseline = target.Baseline,
                IsFree = target.Free,
                Scenarios = scenarioResults,
                TotalQualityScore = scenarioResults.Sum(s => s.QualityScore),
                MaxTotalQualityScore = scenarioResults.Sum(s => s.MaxQualityScore),
                AvgLatencyMs = scenarioResults.Count > 0 ? (int)scenarioResults.Average(s => s.LatencyMs) : 0,
                SuccessCount = scenarioResults.Count(s => s.Success),
                ScenarioCount = scenarioResults.Count
            });

            if (_openRouter.DelayBetweenModelsMs > 0)
                await Task.Delay(_openRouter.DelayBetweenModelsMs, cancellationToken);
        }

        return new LlmBenchmarkReport
        {
            StartedAtUtc = started,
            FinishedAtUtc = DateTime.UtcNow,
            BaselineProvider = "Groq",
            BaselineModelId = _groq.Model,
            FreeModelsTested = freeModels.Count,
            FreeModelsAvailable = (await _openRouterModels.ListFreeTextModelsAsync(cancellationToken)).Count,
            Rows = rows.OrderByDescending(r => r.IsBaseline).ThenByDescending(r => r.QualityPercent).ThenBy(r => r.AvgLatencyMs).ToList(),
            Warning = warnings.Count > 0 ? string.Join(" ", warnings) : null
        };
    }

    private async Task<LlmBenchmarkScenarioResult> RunScenarioAsync(
        (string Provider, string ModelId, string DisplayName, bool Baseline, bool Free) target,
        (string Key, string TitleTr, string System, string User, Func<string?, int> Score) scenario,
        CancellationToken cancellationToken)
    {
        var (baseUrl, apiKey, siteUrl, appName, timeout) = target.Baseline
            ? (_groq.BaseUrl, _groq.ApiKey, null, null, _groq.TimeoutSeconds)
            : (_openRouter.BaseUrl, _openRouter.ApiKey, _openRouter.SiteUrl, _openRouter.AppName, _openRouter.TimeoutSeconds);

        var response = await _chat.CompleteAsync(
            new LlmChatRequest(
                baseUrl,
                apiKey,
                target.ModelId,
                [("system", scenario.System), ("user", scenario.User)],
                0.25,
                siteUrl,
                appName),
            timeout,
            cancellationToken);

        var preview = response.Content?.Trim();
        if (!string.IsNullOrEmpty(preview) && preview.Length > 220)
            preview = preview[..220] + "…";

        var maxScore = 100;
        var quality = response.Success ? scenario.Score(response.Content) : 0;

        return new LlmBenchmarkScenarioResult
        {
            ScenarioKey = scenario.Key,
            ScenarioTitleTr = scenario.TitleTr,
            Success = response.Success,
            LatencyMs = response.LatencyMs,
            QualityScore = quality,
            MaxQualityScore = maxScore,
            Error = response.Error,
            ResponsePreview = preview,
            PromptTokens = response.PromptTokens,
            CompletionTokens = response.CompletionTokens
        };
    }

    private static int ScorePriceInsightJson(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return 0;
        try
        {
            var json = ExtractJson(content);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var score = 0;
            if (root.TryGetProperty("aciklama", out var a) && a.ValueKind == JsonValueKind.String && a.GetString()!.Length > 20) score += 35;
            if (root.TryGetProperty("satin_alma_onerisi", out var b) && b.ValueKind == JsonValueKind.String && b.GetString()!.Length > 10) score += 25;
            if (root.TryGetProperty("olumlu", out var p) && p.ValueKind == JsonValueKind.Array && p.GetArrayLength() > 0) score += 20;
            if (root.TryGetProperty("olumsuz", out var n) && n.ValueKind == JsonValueKind.Array && n.GetArrayLength() > 0) score += 10;
            if (root.TryGetProperty("riskler", out var r) && r.ValueKind == JsonValueKind.Array && r.GetArrayLength() > 0) score += 10;
            return Math.Min(100, score);
        }
        catch
        {
            return content.Contains("piyasa", StringComparison.OrdinalIgnoreCase) ? 25 : 0;
        }
    }

    private static int ScoreListingBlurb(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return 0;
        var t = content.Trim();
        var score = 0;
        if (t.Length >= 80) score += 40;
        if (t.Length >= 150) score += 20;
        if (Regex.IsMatch(t, @"[çğıöşüÇĞİÖŞÜ]")) score += 20;
        if (t.Contains("Corolla", StringComparison.OrdinalIgnoreCase) || t.Contains("Toyota", StringComparison.OrdinalIgnoreCase)) score += 20;
        return Math.Min(100, score);
    }

    private static int ScoreSearchIntent(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return 0;
        var t = content.ToLowerInvariant();
        var score = 0;
        if (t.Contains("istanbul") || t.Contains("İstanbul".ToLowerInvariant())) score += 25;
        if (t.Contains("dizel") || t.Contains("suv")) score += 25;
        if (t.Contains("filtre") || t.Contains("ilan") || t.Contains("araç") || t.Contains("arac")) score += 25;
        if (t.Contains("fiyat") || t.Contains("otomatik") || t.Contains("1.2")) score += 25;
        return Math.Min(100, score);
    }

    private static string ExtractJson(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        return start >= 0 && end > start ? text[start..(end + 1)] : text;
    }
}
