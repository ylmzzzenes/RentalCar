using Microsoft.Extensions.Options;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class CarPriceAnalysisOrchestrator : ICarPriceInsightService
{
    private readonly IRuleBasedMarketAnalyzer _ruleAnalyzer;
    private readonly IPriceInsightLlmComposer _llmComposer;
    private readonly IMachineLearningPriceEstimator _mlEstimator;
    private readonly PriceAnalysisOptions _options;

    public CarPriceAnalysisOrchestrator(
        IRuleBasedMarketAnalyzer ruleAnalyzer,
        IPriceInsightLlmComposer llmComposer,
        IMachineLearningPriceEstimator mlEstimator,
        IOptions<PriceAnalysisOptions> options)
    {
        _ruleAnalyzer = ruleAnalyzer;
        _llmComposer = llmComposer;
        _mlEstimator = mlEstimator;
        _options = options.Value;
    }

    public async Task<CarPriceInsightResult> AnalyzeAsync(
        Car car,
        IReadOnlyList<Car> comparableCars,
        AnalysisEngineType engine = AnalysisEngineType.Hybrid,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(car);

        var rule = _ruleAnalyzer.Analyze(car, comparableCars);

        return engine switch
        {
            AnalysisEngineType.RuleBased => rule,
            AnalysisEngineType.LargeLanguageModel => await BuildWithLlmOnlyAsync(car, rule, cancellationToken),
            AnalysisEngineType.MachineLearning => await BuildWithMachineLearningAsync(car, rule, comparableCars, cancellationToken),
            _ => await BuildHybridAsync(car, rule, cancellationToken)
        };
    }

    private async Task<CarPriceInsightResult> BuildWithLlmOnlyAsync(
        Car car, CarPriceInsightResult rule, CancellationToken cancellationToken)
    {
        var merged = rule with
        {
            Engine = AnalysisEngineType.LargeLanguageModel,
            EngineLabelTr = AnalysisEngineType.LargeLanguageModel.ToDisplayNameTr()
        };
        return await ApplyLlmLayerAsync(car, merged, cancellationToken);
    }

    private async Task<CarPriceInsightResult> BuildHybridAsync(
        Car car, CarPriceInsightResult rule, CancellationToken cancellationToken)
    {
        var ml = await _mlEstimator.TryEstimateAsync(car, cancellationToken);
        var merged = MergeMachineLearning(rule with
        {
            Engine = AnalysisEngineType.Hybrid,
            EngineLabelTr = AnalysisEngineType.Hybrid.ToDisplayNameTr()
        }, ml, fallbackToRule: true);

        if (!ml.IsAvailable && !string.IsNullOrWhiteSpace(ml.UnavailableReason))
            merged = merged with { StatusMessage = ml.UnavailableReason };

        return await ApplyLlmLayerAsync(car, merged, cancellationToken);
    }

    private async Task<CarPriceInsightResult> BuildWithMachineLearningAsync(
        Car car, CarPriceInsightResult rule, IReadOnlyList<Car> comparableCars, CancellationToken cancellationToken)
    {
        var ml = await _mlEstimator.TryEstimateAsync(car, cancellationToken);
        if (!ml.IsAvailable)
        {
            return rule with
            {
                Engine = AnalysisEngineType.MachineLearning,
                EngineLabelTr = AnalysisEngineType.MachineLearning.ToDisplayNameTr(),
                StatusMessage = ml.UnavailableReason ?? "ML modeli henüz aktif değil.",
                Explanation = rule.Explanation + " ML katmanı devre dışı; kural tabanlı piyasa analizi gösteriliyor."
            };
        }

        var merged = MergeMachineLearning(rule with
        {
            Engine = AnalysisEngineType.MachineLearning,
            EngineLabelTr = AnalysisEngineType.MachineLearning.ToDisplayNameTr(),
            StatusMessage = "ML tahmini dahil edildi."
        }, ml, fallbackToRule: false);

        return await ApplyLlmLayerAsync(car, merged, cancellationToken);
    }

    private static CarPriceInsightResult MergeMachineLearning(
        CarPriceInsightResult rule,
        MachineLearningPriceEstimate ml,
        bool fallbackToRule)
    {
        if (!ml.IsAvailable)
            return rule with { UsedMachineLearning = false };

        var reference = ml.Mid ?? rule.ReferencePrice;
        var diffAmount = rule.ListedPrice is > 0 && reference is > 0
            ? rule.ListedPrice.Value - reference.Value
            : rule.DifferenceAmount;
        decimal? diffPercent = rule.ListedPrice is > 0 && reference is > 0
            ? ((rule.ListedPrice.Value - reference.Value) / reference.Value) * 100m
            : rule.DifferencePercent;

        var label = ResolveLabel(diffPercent);
        return rule with
        {
            ReferencePrice = reference,
            PredictedMinPrice = ml.Min,
            PredictedMidPrice = ml.Mid,
            PredictedMaxPrice = ml.Max,
            SuggestedPrice = ml.Mid ?? rule.SuggestedPrice,
            DifferenceAmount = diffAmount,
            DifferencePercent = diffPercent,
            PricePositionLabel = label,
            PricePositionLabelTr = LabelTr(label),
            UsedMachineLearning = true,
            Summary = rule.ListedPrice is > 0 && reference is > 0
                ? $"{LabelTr(label)}. ML referans {reference:N0} TL."
                : rule.Summary
        };
    }

    private async Task<CarPriceInsightResult> ApplyLlmLayerAsync(
        Car car, CarPriceInsightResult baseResult, CancellationToken cancellationToken)
    {
        var llm = await _llmComposer.TryComposeAsync(car, baseResult, cancellationToken);
        if (llm is null || !llm.UsedLlm)
        {
            return baseResult with
            {
                PurchaseAdvice = BuildFallbackPurchaseAdvice(baseResult),
                LlmExplanation = _llmComposer.IsConfigured
                    ? "LLM yanıt alınamadı; sayısal analiz gösteriliyor."
                    : "LLM yapılandırması yok; sayısal analiz gösteriliyor."
            };
        }

        return baseResult with
        {
            UsedLlm = true,
            LlmExplanation = llm.Explanation,
            PurchaseAdvice = string.IsNullOrWhiteSpace(llm.PurchaseAdvice)
                ? BuildFallbackPurchaseAdvice(baseResult)
                : llm.PurchaseAdvice,
            PositiveFactors = llm.PositiveFactors.Count > 0 ? llm.PositiveFactors : baseResult.PositiveFactors,
            NegativeFactors = llm.NegativeFactors.Count > 0 ? llm.NegativeFactors : baseResult.NegativeFactors,
            Risks = llm.Risks.Count > 0 ? llm.Risks : baseResult.Risks
        };
    }

    private static string BuildFallbackPurchaseAdvice(CarPriceInsightResult r) => r.PricePositionLabel switch
    {
        "Underpriced" => "Fiyat piyasanın altında görünüyor; ekspertiz sonrası hızlı karar değerlendirilebilir.",
        "Overpriced" => "Fiyat üst bantta; pazarlık ve alternatif ilan kıyası önerilir.",
        _ => "Fiyat dengeli bandda; araç geçmişi ve ekspertiz ile karar verin."
    };

    private static string ResolveLabel(decimal? differencePercent)
    {
        if (differencePercent is null) return "Unknown";
        if (differencePercent <= -10m) return "Underpriced";
        if (differencePercent >= 10m) return "Overpriced";
        return "Fair";
    }

    private static string LabelTr(string label) => label switch
    {
        "Underpriced" => "Piyasanın altında",
        "Overpriced" => "Piyasanın üstünde",
        "Fair" => "Dengeli",
        _ => "Belirsiz"
    };
}
