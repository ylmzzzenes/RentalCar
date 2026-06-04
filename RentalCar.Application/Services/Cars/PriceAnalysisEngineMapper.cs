using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Services.Cars;

public static class PriceAnalysisEngineMapper
{
    public static PriceAnalysisResult FromRuleBased(CarPriceInsightResult rule, Car car)
    {
        var diffPct = rule.DifferencePercent;
        var labelTr = rule.PricePositionLabelTr ?? "Belirsiz";
        var severity = diffPct switch
        {
            <= -10m => "success",
            >= 10m => "danger",
            _ => "neutral"
        };

        return new PriceAnalysisResult
        {
            CarId = car.Id,
            CarTitle = BuildTitle(car),
            ListedPrice = rule.ListedPrice,
            ReferencePrice = rule.ReferencePrice,
            ReferenceSource = rule.ReferencePrice is > 0
                ? ReferencePriceSources.SimilarListingMedian
                : ReferencePriceSources.InsufficientData,
            MarketMedianPrice = rule.MarketMedianPrice,
            MarketAveragePrice = rule.MarketAveragePrice,
            SimilarListingCount = rule.ComparableCarsCount,
            MarketCriteria = "Benzer ilanlar (marka, model, yıl, km aralığı)",
            DifferenceAmount = rule.DifferenceAmount,
            DifferencePercent = rule.DifferencePercent,
            PriceLabel = MapRuleLabelToPriceLabel(labelTr),
            PriceLabelSeverity = severity,
            PriceLabelExplanation = rule.Explanation,
            ConfidenceLevel = rule.ConfidenceScore switch
            {
                >= 75 => PriceConfidenceLevel.High,
                >= 50 => PriceConfidenceLevel.Medium,
                _ => PriceConfidenceLevel.Low
            },
            ConfidenceExplanation = $"{rule.ComparableCarsCount} benzer ilan ile kural tabanlı piyasa analizi.",
            PositiveFactors = rule.PositiveFactors,
            RiskFactors = rule.Risks,
            Summary = rule.Summary,
            Recommendation = rule.Summary,
            MarketPerspective = rule.ReferencePrice is > 0
                ? new PricePerspectiveSnapshot
                {
                    ReferencePrice = rule.ReferencePrice,
                    DifferenceAmount = rule.DifferenceAmount,
                    DifferencePercent = rule.DifferencePercent,
                    Label = labelTr,
                    Severity = severity,
                    SourceDescription = "Benzer ilan medyanı (kural tabanlı)"
                }
                : null,
            UsedMachineLearning = false
        };
    }

    private static string MapRuleLabelToPriceLabel(string labelTr) => labelTr switch
    {
        "Piyasanın altında" => "Uygun Fiyatlı",
        "Piyasanın üstünde" => "Pahalı",
        "Dengeli" => "Piyasa Değerinde",
        _ => labelTr
    };

    private static string BuildTitle(Car car) =>
        $"{car.CatalogBrand ?? car.Brand ?? "Araç"} {car.CatalogModelName ?? car.Model ?? ""}".Trim();
}
