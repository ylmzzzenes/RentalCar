using Microsoft.Extensions.Options;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Application.Services.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class EngineScopedPriceAnalysisService : IEngineScopedPriceAnalysisService
{
    private readonly ICarPriceAnalysisService _hybridAnalysis;
    private readonly IRuleBasedMarketAnalyzer _ruleAnalyzer;
    private readonly IMachineLearningPriceEstimator _mlEstimator;
    private readonly IPriceLabelService _priceLabel;
    private readonly IPriceAnalysisNarrativeService _narrative;
    private readonly PriceAnalysisOptions _priceOptions;

    public EngineScopedPriceAnalysisService(
        ICarPriceAnalysisService hybridAnalysis,
        IRuleBasedMarketAnalyzer ruleAnalyzer,
        IMachineLearningPriceEstimator mlEstimator,
        IPriceLabelService priceLabel,
        IPriceAnalysisNarrativeService narrative,
        IOptions<PriceAnalysisOptions> priceOptions)
    {
        _hybridAnalysis = hybridAnalysis;
        _ruleAnalyzer = ruleAnalyzer;
        _mlEstimator = mlEstimator;
        _priceLabel = priceLabel;
        _narrative = narrative;
        _priceOptions = priceOptions.Value;
    }

    public Task<EnginePriceAnalysisBundle> AnalyzeAsync(
        Car car,
        IReadOnlyList<Car> similarCars,
        int? reliabilityScore,
        AnalysisEngineType engine,
        CancellationToken cancellationToken = default) =>
        engine switch
        {
            AnalysisEngineType.RuleBased => AnalyzeRuleBasedAsync(car, similarCars, cancellationToken),
            AnalysisEngineType.MachineLearning => AnalyzeMachineLearningAsync(car, cancellationToken),
            AnalysisEngineType.LargeLanguageModel => AnalyzeLlmOnlyAsync(car, cancellationToken),
            _ => AnalyzeHybridAsync(car, similarCars, reliabilityScore, cancellationToken)
        };

    private Task<EnginePriceAnalysisBundle> AnalyzeHybridAsync(
        Car car,
        IReadOnlyList<Car> similarCars,
        int? reliabilityScore,
        CancellationToken cancellationToken)
    {
        return RunHybridAsync(car, similarCars, reliabilityScore, cancellationToken);
    }

    private async Task<EnginePriceAnalysisBundle> RunHybridAsync(
        Car car,
        IReadOnlyList<Car> similarCars,
        int? reliabilityScore,
        CancellationToken cancellationToken)
    {
        var pa = await _hybridAnalysis.AnalyzeAsync(
            car, similarCars, reliabilityScore, includeNarrative: true, cancellationToken);
        var pi = PriceAnalysisLegacyMapper.ToInsight(pa, AnalysisEngineType.Hybrid);
        return new EnginePriceAnalysisBundle { PriceAnalysis = pa, PriceInsight = pi };
    }

    private Task<EnginePriceAnalysisBundle> AnalyzeRuleBasedAsync(
        Car car,
        IReadOnlyList<Car> similarCars,
        CancellationToken cancellationToken)
    {
        var rule = _ruleAnalyzer.Analyze(car, similarCars);
        var pa = PriceAnalysisEngineMapper.FromRuleBased(rule, car);
        return Task.FromResult(new EnginePriceAnalysisBundle
        {
            PriceAnalysis = pa,
            PriceInsight = rule
        });
    }

    private async Task<EnginePriceAnalysisBundle> AnalyzeMachineLearningAsync(
        Car car,
        CancellationToken cancellationToken)
    {
        MachineLearningPriceEstimate? ml = null;
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(12));
            ml = await _mlEstimator.TryEstimateAsync(car, cts.Token);
        }
        catch
        {
            // fallback to stored predictions
        }

        var rawMid = ml?.IsAvailable == true && ml.Mid is > 0
            ? ml.Mid
            : car.PredictedPriceMid is > 0 ? car.PredictedPriceMid : null;

        decimal? mlMid = null;
        decimal? mlLow = null;
        decimal? mlHigh = null;

        if (rawMid is > 0)
        {
            var likelyUnadjusted = car.PredictedPriceMid is > 0
                && car.PredictedPriceMin == car.PredictedPriceMid
                && car.PredictedPriceMax == car.PredictedPriceMid;
            var applyStale = ml?.IsAvailable == true
                || (ml is not { IsAvailable: true } && likelyUnadjusted);

            var band = MlPricePresentation.Apply(
                ml?.IsAvailable == true ? ml.Mid : rawMid,
                ml?.Min ?? car.PredictedPriceMin,
                ml?.Max ?? car.PredictedPriceMax,
                _priceOptions,
                applyStaleDataAdjustment: applyStale);
            mlMid = band.Mid;
            mlLow = band.Low;
            mlHigh = band.High;
        }

        var listed = car.ListedPrice is > 0 ? car.ListedPrice : null;
        var diffAmount = CalcDiffAmount(listed, mlMid);
        var diffPercent = CalcDiffPercent(listed, mlMid);
        var label = _priceLabel.Resolve(diffPercent);
        var mlPerspective = BuildPerspective(listed, mlMid, "ML tahmini (güncellenmiş model)", _priceLabel);

        var title = $"{car.CatalogBrand ?? car.Brand ?? "Araç"} {car.CatalogModelName ?? car.Model ?? ""}".Trim();
        var status = ml?.IsAvailable != true && mlMid is null or <= 0
            ? "ML servisi yanıt vermedi; kayıtlı tahmin de yok."
            : ml?.IsAvailable != true
                ? "Canlı ML servisi kullanılamadı; kayıtlı tahmin gösteriliyor."
                : null;

        var pa = new PriceAnalysisResult
        {
            CarId = car.Id,
            CarTitle = title,
            ListedPrice = listed,
            ReferencePrice = mlMid,
            ReferenceSource = mlMid is > 0
                ? ReferencePriceSources.MlPrediction
                : ReferencePriceSources.InsufficientData,
            PredictedPrice = mlMid,
            PredictedPriceLow = mlLow,
            PredictedPriceHigh = mlHigh,
            UsedMachineLearning = mlMid is > 0,
            DifferenceAmount = diffAmount,
            DifferencePercent = diffPercent,
            PriceLabel = label.Label,
            PriceLabelSeverity = label.Severity,
            PriceLabelExplanation = label.Explanation,
            ConfidenceLevel = ml?.IsAvailable == true ? PriceConfidenceLevel.Medium : PriceConfidenceLevel.Low,
            ConfidenceExplanation = ml?.IsAvailable == true
                ? "Yalnızca makine öğrenmesi tahmini kullanıldı (eski veri düzeltmesi uygulanmış olabilir)."
                : "ML tahmini sınırlı güvenle gösteriliyor.",
            PositiveFactors = BuildMlPositives(car, diffPercent),
            RiskFactors = BuildMlRisks(car, mlMid, ml),
            Summary = mlMid is > 0
                ? $"ML analizi: orta tahmin {mlMid:N0} TL, band {mlLow:N0}–{mlHigh:N0} TL. İlan farkı: {FormatDiff(diffAmount, diffPercent)}. Etiket: {label.Label}."
                : "ML tahmini üretilemedi.",
            Recommendation = label.Severity switch
            {
                "success" => "ML tahmine göre fiyat avantajlı görünüyor; yine de ekspertiz önerilir.",
                "danger" => "ML tahmine göre ilan pahalı; pazarlık düşünülmeli.",
                "warning" => "ML tahmine göre fiyat üst bantta; dikkatli değerlendirin.",
                _ => "ML tahmini ile karar vermeden önce ilan detaylarını doğrulayın."
            },
            MlPerspective = mlPerspective
        };

        var pi = PriceAnalysisLegacyMapper.ToInsight(pa, AnalysisEngineType.MachineLearning);
        if (!string.IsNullOrWhiteSpace(status))
            pi = pi with { StatusMessage = status };

        return new EnginePriceAnalysisBundle { PriceAnalysis = pa, PriceInsight = pi };
    }

    private async Task<EnginePriceAnalysisBundle> AnalyzeLlmOnlyAsync(
        Car car,
        CancellationToken cancellationToken)
    {
        var title = $"{car.CatalogBrand ?? car.Brand ?? "Araç"} {car.CatalogModelName ?? car.Model ?? ""}".Trim();
        var skeleton = new PriceAnalysisResult
        {
            CarId = car.Id,
            CarTitle = title,
            ListedPrice = car.ListedPrice is > 0 ? car.ListedPrice : null,
            ReferenceSource = ReferencePriceSources.InsufficientData,
            PriceLabel = "LLM değerlendirmesi",
            PriceLabelSeverity = "neutral",
            ConfidenceLevel = PriceConfidenceLevel.Medium,
            ConfidenceExplanation = "Yalnızca LLM (Groq) niteliksel fiyat analizi; sayısal referans gösterilmez."
        };

        var llm = await _narrative.AnalyzeLlmAsync(car, skeleton, cancellationToken);
        var decision = llm.ShortDecision ?? llm.Detail;
        var pa = skeleton with
        {
            LlmAnalysis = llm,
            Summary = !string.IsNullOrWhiteSpace(decision)
                ? $"LLM kısa karar: {decision}"
                : llm.Explanation,
            Recommendation = llm.PurchaseAdvice,
            PriceLabel = decision ?? skeleton.PriceLabel,
            PriceLabelSeverity = SeverityFromLlm(decision),
            PositiveFactors = llm.PositiveFactors,
            RiskFactors = llm.RiskFactors,
            SellerQuestions = llm.SellerQuestions
        };

        var pi = PriceAnalysisLegacyMapper.ToInsight(pa, AnalysisEngineType.LargeLanguageModel);
        return new EnginePriceAnalysisBundle { PriceAnalysis = pa, PriceInsight = pi };
    }

    private static string SeverityFromLlm(string? decision)
    {
        if (string.IsNullOrWhiteSpace(decision)) return "neutral";
        if (decision.Contains("Riskli", StringComparison.OrdinalIgnoreCase)
            || decision.Contains("Pahalı", StringComparison.OrdinalIgnoreCase))
            return "danger";
        if (decision.Contains("Uygun", StringComparison.OrdinalIgnoreCase)
            || decision.Contains("Makul", StringComparison.OrdinalIgnoreCase))
            return "success";
        if (decision.Contains("Temkinli", StringComparison.OrdinalIgnoreCase))
            return "warning";
        return "neutral";
    }

    private static PricePerspectiveSnapshot? BuildPerspective(
        decimal? listed, decimal? reference, string source, IPriceLabelService priceLabel)
    {
        if (reference is not > 0) return null;
        var diffAmount = CalcDiffAmount(listed, reference);
        var diffPercent = CalcDiffPercent(listed, reference);
        var label = priceLabel.Resolve(diffPercent);
        return new PricePerspectiveSnapshot
        {
            ReferencePrice = reference,
            DifferenceAmount = diffAmount,
            DifferencePercent = diffPercent,
            Label = label.Label,
            Severity = label.Severity,
            SourceDescription = source
        };
    }

    private static decimal? CalcDiffAmount(decimal? listed, decimal? reference)
    {
        if (listed is not > 0 || reference is not > 0) return null;
        return listed.Value - reference.Value;
    }

    private static decimal? CalcDiffPercent(decimal? listed, decimal? reference)
    {
        if (listed is not > 0 || reference is not > 0) return null;
        return Math.Round(((listed.Value - reference.Value) / reference.Value) * 100m, 1);
    }

    private static string FormatDiff(decimal? amount, decimal? percent)
    {
        var a = amount.HasValue ? $"{amount:N0} TL" : "—";
        var p = percent.HasValue ? $"%{percent.Value:N1}" : "—";
        return $"{a} ({p})";
    }

    private static IReadOnlyList<string> BuildMlPositives(Car car, decimal? diffPercent)
    {
        var list = new List<string>();
        if (diffPercent is <= -7m) list.Add("İlan fiyatı ML tahmininin altında.");
        if (car.ModelYear >= DateTime.UtcNow.Year - 5) list.Add("Model yılı güncel.");
        if (car.OdometerKm is > 0 and < 120_000) list.Add("Kilometre makul aralıkta.");
        return list.Take(4).ToList();
    }

    private static IReadOnlyList<string> BuildMlRisks(
        Car car, decimal? mlMid, MachineLearningPriceEstimate? ml)
    {
        var risks = new List<string>();
        if (mlMid is null or <= 0)
            risks.Add("ML tahmini alınamadı.");
        if (ml?.IsAvailable == false)
            risks.Add("Canlı ML servisine ulaşılamadı; tahmin güncelliği sınırlı olabilir.");
        if (car.HasAccidentRecord == 1)
            risks.Add("Hasar kaydı bildirilmiş.");
        if (risks.Count == 0)
            risks.Add("ML tahmini tek başına karar için yeterli değil; ekspertiz önerilir.");
        return risks.Take(5).ToList();
    }
}
