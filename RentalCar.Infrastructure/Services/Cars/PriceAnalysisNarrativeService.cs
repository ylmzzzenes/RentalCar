using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Extensions;
using RentalCar.Infrastructure.AI.Assistant;
using RentalCar.Infrastructure.AI.Services;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class PriceAnalysisNarrativeService : IPriceAnalysisNarrativeService
{
    private readonly LlmChatCompletionClient _llm;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PriceAnalysisNarrativeService> _logger;

    public PriceAnalysisNarrativeService(
        LlmChatCompletionClient llm,
        IConfiguration configuration,
        ILogger<PriceAnalysisNarrativeService> logger)
    {
        _llm = llm;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<LlmPriceAnalysisSection> AnalyzeLlmAsync(
        Car car,
        PriceAnalysisResult deterministicResult,
        CancellationToken cancellationToken = default)
    {
        var llmOpts = AssistantLlmOptionsResolver.Resolve(_configuration);
        if (string.IsNullOrWhiteSpace(llmOpts.ApiKey))
            return EmptyLlm("Groq (Assistant) API anahtarı yok; yalnızca sayısal analiz gösteriliyor.");

        var timeoutSec = Math.Min(Math.Max(llmOpts.TimeoutSeconds, 10), 45);

        try
        {
            var payload = BuildUserPayload(car, deterministicResult);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));

            _logger.LogDebug(
                "LLM fiyat analizi {Provider} model={Model} CarId={CarId}",
                AssistantLlmOptionsResolver.ProviderLabel(llmOpts.BaseUrl),
                llmOpts.Model,
                car.Id);

            var response = await _llm.CompleteAsync(new LlmChatRequest(
                llmOpts.BaseUrl,
                llmOpts.ApiKey,
                llmOpts.Model,
                new[]
                {
                    ("system", PriceAnalysisLlmPrompt.SystemPrompt),
                    ("user", payload)
                },
                Temperature: 0.25,
                SiteUrl: llmOpts.SiteUrl,
                AppName: llmOpts.AppName), timeoutSec, cts.Token);

            if (!response.Success || string.IsNullOrWhiteSpace(response.Content))
                return EmptyLlm("LLM yanıtı alınamadı; sayısal analiz geçerlidir.");

            return ParseMarkdownReport(response.Content.Trim());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LLM fiyat analizi başarısız CarId={CarId}", car.Id);
            return EmptyLlm("LLM analizi tamamlanamadı; ML ve piyasa metrikleri kullanılabilir.");
        }
    }

    public string BuildDeterministicSummary(PriceAnalysisResult r)
    {
        if (r.ListedPrice is not > 0 || r.ReferencePrice is not > 0)
            return "Sayısal referans üretilemedi. ML tahmini ve benzer ilan verisi sınırlı olabilir.";

        var src = ReferenceSourceTr(r.ReferenceSource);
        var diffPct = r.DifferencePercent.HasValue ? $"%{r.DifferencePercent.Value:N1}" : "—";
        var neg = r.NegotiationMinPrice is > 0 && r.NegotiationMaxPrice is > 0
            ? $" Teklif aralığı: {r.NegotiationMinPrice:N0}–{r.NegotiationMaxPrice:N0} TL."
            : string.Empty;

        return $"Sistem değerlendirmesi: «{r.PriceLabel}». İlan {r.ListedPrice:N0} TL, birleşik referans {r.ReferencePrice:N0} TL ({src}), fark {r.DifferenceAmount:N0} TL ({diffPct}).{neg}";
    }

    private static string BuildUserPayload(Car car, PriceAnalysisResult r)
    {
        var hasMl = r.PredictedPrice is > 0;
        var hasMarket = r.MarketMedianPrice is > 0 && r.SimilarListingCount > 0;
        var desc = FirstNonEmpty(car.FullDescription, car.ShortDescription);
        var bodyNotes = car.BodyWorkNotes;

        var data = new Dictionary<string, object?>
        {
            ["veri_kullanilabilirligi"] = new
            {
                ml_tahmini_var = hasMl,
                benzer_ilan_var = hasMarket,
                benzer_ilan_sayisi = r.SimilarListingCount,
                uyari = "Pahalı/ucuz kararı tamamen senin; sistem referansı veya önceden hesaplanmış etiket kullanma."
            },
            ["arac"] = new
            {
                baslik = r.CarTitle,
                marka = car.CatalogBrand ?? car.Brand,
                model = car.CatalogModelName ?? car.Model,
                seri = car.Series,
                paket = car.TrimPackage,
                yil = car.ModelYear,
                km = car.OdometerKm,
                yakit = car.FuelType.GetDisplayName(),
                vites = car.Transmission.GetDisplayName(),
                kasa = car.BodyStyleLabel ?? car.BodyType.ToString(),
                sehir = car.City,
                ilan_fiyati = r.ListedPrice,
                tramer = car.HasAccidentRecord == 1 ? "Bildirilmiş" : car.HasAccidentRecord == 0 ? "Bildirilmemiş" : "Belirtilmemiş",
                degisen_boya = string.IsNullOrWhiteSpace(bodyNotes) ? "Belirtilmemiş" : bodyNotes,
                servis_gecmisi = car.HasServiceHistory == 1 ? "Var" : car.HasServiceHistory == 0 ? "Yok" : "Belirtilmemiş",
                onceki_sahip = car.PreviousOwnerCount,
                motor_hp = car.EnginePowerHp,
                motor_hacmi = car.EngineDisplacementLiters,
                foto_sayisi = car.ImageUrls.Count,
                aciklama_uzunlugu = desc?.Length ?? 0,
                aciklama_ozet = desc is { Length: > 400 } ? desc[..400] + "…" : desc
            }
        };

        if (hasMl)
        {
            data["ml_tahmini_bant"] = new
            {
                not = "Eski eğitim verisine göre güncellenmiş tahmin bandı; tek başına karar verdirmez.",
                orta = r.PredictedPrice,
                alt = r.PredictedPriceLow,
                ust = r.PredictedPriceHigh
            };
        }

        if (hasMarket)
        {
            data["benzer_ilan_ozet"] = new
            {
                not = "Yalnızca bağlam; pahalı/ucuz kararında birincil kaynak değil.",
                medyan = r.MarketMedianPrice,
                adet = r.SimilarListingCount
            };
        }

        return "Aşağıdaki JSON araç ve (varsa) referans verileridir. Yukarıdaki formatta Türkçe fiyat analizi yaz.\n\n" +
               JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
    }

    private static LlmPriceAnalysisSection ParseMarkdownReport(string markdown)
    {
        var shortDecision = ExtractSection(markdown, "Kısa Karar");
        var priceComment = ExtractSection(markdown, "Fiyat Yorumu");
        var supports = ExtractBullets(ExtractSection(markdown, "Fiyatı Destekleyen Faktörler"));
        var risks = ExtractBullets(ExtractSection(markdown, "Dikkat Edilmesi Gerekenler"));
        var negotiation = ExtractSection(markdown, "Pazarlık Yorumu");
        var questions = ExtractBullets(ExtractSection(markdown, "Satıcıya Sorulacak Sorular"));
        var confidence = ExtractSection(markdown, "Güven Düzeyi");

        if (questions.Count == 0)
            questions = new List<string>
            {
                "Tramer kaydı var mı?",
                "Değişen veya boyalı parça var mı?",
                "Güncel ekspertiz raporu mevcut mu?"
            };

        var summary = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(shortDecision))
            summary.AppendLine(shortDecision);
        if (!string.IsNullOrWhiteSpace(priceComment))
            summary.AppendLine(priceComment);

        return new LlmPriceAnalysisSection
        {
            UsedLlm = true,
            FormattedReport = markdown,
            ShortDecision = ExtractShortDecisionLabel(shortDecision),
            Explanation = summary.Length > 0 ? summary.ToString().Trim() : Truncate(priceComment, 400),
            PurchaseAdvice = negotiation,
            Detail = shortDecision,
            ConfidenceLevelTr = Truncate(confidence, 120),
            PositiveFactors = supports,
            RiskFactors = risks,
            SellerQuestions = questions
        };
    }

    private static string? ExtractShortDecisionLabel(string shortDecisionSection)
    {
        if (string.IsNullOrWhiteSpace(shortDecisionSection))
            return null;

        var m = Regex.Match(shortDecisionSection,
            @":\s*(Uygun|Makul|Temkinli|Pahalı Görünüyor|Riskli Görünüyor)",
            RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : Truncate(shortDecisionSection.Trim(), 48);
    }

    private static string ExtractSection(string text, string heading)
    {
        var pattern = $@"##\s*{Regex.Escape(heading)}\s*\r?\n(.*?)(?=\r?\n##\s|\z)";
        var m = Regex.Match(text, pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : string.Empty;
    }

    private static List<string> ExtractBullets(string section)
    {
        if (string.IsNullOrWhiteSpace(section)) return new List<string>();
        return section.Split('\n')
            .Select(l => l.Trim().TrimStart('-', '•', '*').Trim())
            .Where(l => l.Length > 2)
            .Take(5)
            .ToList();
    }

    private static string Truncate(string? s, int max) =>
        string.IsNullOrEmpty(s) || s.Length <= max ? s ?? "" : s[..max].Trim() + "…";

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var v in values)
            if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
        return null;
    }

    private static LlmPriceAnalysisSection EmptyLlm(string message) => new()
    {
        UsedLlm = false,
        Explanation = message,
        FormattedReport = message
    };

    private static string ReferenceSourceTr(string source) => source switch
    {
        ReferencePriceSources.WeightedMlAndMarket => "ML + benzer ilan ağırlıklı",
        ReferencePriceSources.SimilarListingMedian => "benzer ilan medyanı",
        ReferencePriceSources.MlPrediction => "ML tahmini",
        _ => "sınırlı veri"
    };
}
