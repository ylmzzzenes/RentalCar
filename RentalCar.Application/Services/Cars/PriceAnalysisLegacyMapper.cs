using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;

namespace RentalCar.Application.Services.Cars;

public static class PriceAnalysisLegacyMapper
{
    public static CarPriceInsightResult ToInsight(PriceAnalysisResult r, AnalysisEngineType engine)
    {
        var legacyLabel = MapLegacyLabel(r.PriceLabel);
        return new CarPriceInsightResult
        {
            Engine = engine,
            EngineLabelTr = engine.ToDisplayNameTr(),
            StatusMessage = r.ReferenceSource == ReferencePriceSources.InsufficientData
                ? "Referans fiyat için yeterli veri yok; ML veya benzer ilan eksik olabilir."
                : null,
            ListedPrice = r.ListedPrice,
            ReferencePrice = r.ReferencePrice,
            MarketAveragePrice = r.MarketAveragePrice,
            MarketMedianPrice = r.MarketMedianPrice,
            PredictedMinPrice = r.PredictedPriceLow,
            PredictedMidPrice = r.PredictedPrice,
            PredictedMaxPrice = r.PredictedPriceHigh,
            SuggestedPrice = r.NegotiationMaxPrice ?? r.ReferencePrice,
            DifferenceAmount = r.DifferenceAmount,
            DifferencePercent = r.DifferencePercent,
            PricePositionLabel = legacyLabel,
            PricePositionLabelTr = r.PriceLabel,
            ConfidenceScore = r.ConfidenceLevel switch
            {
                PriceConfidenceLevel.High => 85,
                PriceConfidenceLevel.Medium => 65,
                _ => 40
            },
            ComparableCarsCount = r.SimilarListingCount,
            Summary = r.Summary,
            Explanation = BuildExplanation(r),
            LlmExplanation = r.LlmAnalysis?.Explanation ?? string.Empty,
            PurchaseAdvice = r.LlmAnalysis?.UsedLlm == true && !string.IsNullOrWhiteSpace(r.LlmAnalysis.PurchaseAdvice)
                ? r.LlmAnalysis.PurchaseAdvice
                : r.Recommendation,
            PositiveFactors = r.LlmAnalysis?.UsedLlm == true && r.LlmAnalysis.PositiveFactors.Count > 0
                ? r.LlmAnalysis.PositiveFactors
                : r.PositiveFactors,
            NegativeFactors = r.RiskFactors.Where(x =>
                x.Contains("üzerinde", StringComparison.OrdinalIgnoreCase) ||
                x.Contains("eksik", StringComparison.OrdinalIgnoreCase)).Take(3).ToList(),
            Risks = r.LlmAnalysis?.UsedLlm == true && r.LlmAnalysis.RiskFactors.Count > 0
                ? r.LlmAnalysis.RiskFactors
                : r.RiskFactors,
            UsedMachineLearning = r.UsedMachineLearning,
            UsedLlm = r.LlmAnalysis?.UsedLlm ?? false
        };
    }

    private static string BuildExplanation(PriceAnalysisResult r)
    {
        var src = r.ReferenceSource switch
        {
            ReferencePriceSources.WeightedMlAndMarket => "ML + benzer ilan ağırlıklı",
            ReferencePriceSources.SimilarListingMedian => "Benzer ilan medyanı",
            ReferencePriceSources.MlPrediction => "ML tahmini",
            _ => "Yetersiz veri"
        };
        return $"İlan {r.ListedPrice:N0} TL · Referans {r.ReferencePrice:N0} TL ({src}) · Benzer ilan: {r.SimilarListingCount} · {r.NegotiationGuidance}";
    }

    private static string MapLegacyLabel(string label) => label switch
    {
        "Uygun Fiyatlı" or "Piyasanın Çok Altında" => "Underpriced",
        "Pahalı" or "Biraz Pahalı" or "Çok Pahalı / Riskli" => "Overpriced",
        "Piyasa Değerinde" => "Fair",
        _ => "Unknown"
    };
}
