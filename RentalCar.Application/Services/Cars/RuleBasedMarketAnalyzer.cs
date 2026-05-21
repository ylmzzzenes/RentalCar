using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Services.Cars;

public sealed class RuleBasedMarketAnalyzer : IRuleBasedMarketAnalyzer
{
    public CarPriceInsightResult Analyze(Car car, IReadOnlyList<Car> comparableCars)
    {
        ArgumentNullException.ThrowIfNull(car);

        var validComparableCars = comparableCars
            .Where(c => c is not null && c.ListedPrice is > 0)
            .ToList();

        var listedPrice = car.ListedPrice;
        var marketPrices = validComparableCars
            .Select(x => x.ListedPrice!.Value)
            .OrderBy(x => x)
            .ToList();

        decimal? marketAverage = marketPrices.Count > 0 ? marketPrices.Average() : null;
        decimal? marketMedian = marketPrices.Count > 0 ? CalculateMedian(marketPrices) : null;
        var referencePrice = ResolveReferencePrice(marketMedian, marketAverage);
        var differenceAmount = CalculateDifferenceAmount(listedPrice, referencePrice);
        var differencePercent = CalculateDifferencePercent(listedPrice, referencePrice);
        var label = ResolvePricePositionLabel(differencePercent);
        var labelTr = ResolvePricePositionLabelTr(label);
        var suggestedPrice = referencePrice;
        var confidenceScore = CalculateConfidenceScore(validComparableCars.Count, marketAverage, marketMedian);
        var risks = BuildRisks(car, listedPrice, referencePrice, validComparableCars.Count);
        var positive = BuildPositiveFactors(car, listedPrice, referencePrice);
        var negative = BuildNegativeFactors(car, listedPrice, referencePrice);

        return new CarPriceInsightResult
        {
            Engine = AnalysisEngineType.RuleBased,
            EngineLabelTr = AnalysisEngineType.RuleBased.ToDisplayNameTr(),
            ListedPrice = listedPrice,
            ReferencePrice = referencePrice,
            MarketAveragePrice = marketAverage,
            MarketMedianPrice = marketMedian,
            SuggestedPrice = suggestedPrice,
            DifferenceAmount = differenceAmount,
            DifferencePercent = differencePercent,
            PricePositionLabel = label,
            PricePositionLabelTr = labelTr,
            ConfidenceScore = confidenceScore,
            ComparableCarsCount = validComparableCars.Count,
            Summary = BuildSummary(listedPrice, referencePrice, labelTr, differencePercent),
            Explanation = BuildRuleExplanation(listedPrice, referencePrice, marketAverage, marketMedian, validComparableCars.Count, labelTr),
            PositiveFactors = positive,
            NegativeFactors = negative,
            Risks = risks,
            ComparableCarNotes = BuildComparableCarNotes(validComparableCars),
            UsedMachineLearning = false,
            UsedLlm = false
        };
    }

    private static decimal? CalculateMedian(IReadOnlyList<decimal> sortedPrices)
    {
        if (sortedPrices.Count == 0) return null;
        var mid = sortedPrices.Count / 2;
        return sortedPrices.Count % 2 == 0
            ? (sortedPrices[mid - 1] + sortedPrices[mid]) / 2m
            : sortedPrices[mid];
    }

    private static decimal? ResolveReferencePrice(decimal? marketMedian, decimal? marketAverage)
    {
        if (marketMedian is > 0) return marketMedian;
        if (marketAverage is > 0) return marketAverage;
        return null;
    }

    private static decimal? CalculateDifferenceAmount(decimal? listedPrice, decimal? referencePrice)
    {
        if (listedPrice is not > 0 || referencePrice is not > 0) return null;
        return listedPrice.Value - referencePrice.Value;
    }

    private static decimal? CalculateDifferencePercent(decimal? listedPrice, decimal? referencePrice)
    {
        if (listedPrice is not > 0 || referencePrice is not > 0) return null;
        return ((listedPrice.Value - referencePrice.Value) / referencePrice.Value) * 100m;
    }

    private static string ResolvePricePositionLabel(decimal? differencePercent)
    {
        if (differencePercent is null) return "Unknown";
        if (differencePercent <= -10m) return "Underpriced";
        if (differencePercent >= 10m) return "Overpriced";
        return "Fair";
    }

    private static string ResolvePricePositionLabelTr(string label) => label switch
    {
        "Underpriced" => "Piyasanın altında",
        "Overpriced" => "Piyasanın üstünde",
        "Fair" => "Dengeli",
        _ => "Belirsiz"
    };

    private static int CalculateConfidenceScore(int comparableCarsCount, decimal? marketAverage, decimal? marketMedian)
    {
        var score = 40;
        if (marketAverage is > 0) score += 15;
        if (marketMedian is > 0) score += 15;
        score += comparableCarsCount switch { >= 10 => 25, >= 5 => 18, >= 3 => 12, >= 1 => 6, _ => 0 };
        return Math.Min(score, 100);
    }

    private static IReadOnlyList<string> BuildPositiveFactors(Car car, decimal? listedPrice, decimal? referencePrice)
    {
        var factors = new List<string>();
        if (referencePrice is > 0 && listedPrice is > 0 && listedPrice <= referencePrice * 1.03m)
            factors.Add("İlan fiyatı benzer ilan referansına yakın.");
        if (car.ModelYear.HasValue && car.OdometerKm.HasValue)
            factors.Add("Yıl ve kilometre bilgisi mevcut; kıyas güvenilirliği artar.");
        return factors;
    }

    private static IReadOnlyList<string> BuildNegativeFactors(Car car, decimal? listedPrice, decimal? referencePrice)
    {
        var factors = new List<string>();
        if (referencePrice is > 0 && listedPrice is > 0 && listedPrice >= referencePrice * 1.10m)
            factors.Add("İlan fiyatı benzer ilan referansının belirgin üzerinde.");
        if (listedPrice is null or <= 0)
            factors.Add("Liste fiyatı eksik; piyasa kıyası zayıf.");
        return factors;
    }

    private static IReadOnlyList<string> BuildRisks(Car car, decimal? listedPrice, decimal? referencePrice, int comparableCount)
    {
        var risks = new List<string>();
        if (comparableCount < 3)
            risks.Add("Benzer ilan sayısı düşük; referans fiyat belirsizliği yüksek.");
        if (referencePrice is null or <= 0)
            risks.Add("Piyasa referansı üretilemedi; karar için daha fazla ilan gerekir.");
        if (car.HasAccidentRecord == 1)
            risks.Add("Hasar kaydı bildirilmiş; ekspertiz önerilir.");
        if (listedPrice is > 0 && referencePrice is > 0 && listedPrice >= referencePrice * 1.15m)
            risks.Add("Fiyat üst bandında; pazarlık ve detaylı inceleme şart.");
        if (risks.Count == 0)
            risks.Add("Standart ikinci el riskleri geçerli; ekspertiz ve kayıt sorgusu önerilir.");
        return risks;
    }

    private static IReadOnlyList<string> BuildComparableCarNotes(IReadOnlyList<Car> comparableCars) =>
        comparableCars.Take(5).Select(x =>
            $"{(x.Brand ?? x.CatalogBrand ?? "-")} {(x.Model ?? x.CatalogModelName ?? "-")}, " +
            $"{x.ModelYear?.ToString() ?? "-"}, {x.OdometerKm?.ToString("N0") ?? "-"} km, {x.ListedPrice?.ToString("N0") ?? "-"} TL").ToList();

    private static string BuildSummary(decimal? listedPrice, decimal? referencePrice, string labelTr, decimal? differencePercent)
    {
        if (listedPrice is not > 0 || referencePrice is not > 0)
            return "Bu ilan için yeterli piyasa kıyası üretilemedi.";
        return $"{labelTr}. İlan fiyatı referans fiyata göre yaklaşık %{Math.Round(Math.Abs(differencePercent ?? 0), 1)} fark gösteriyor.";
    }

    private static string BuildRuleExplanation(
        decimal? listedPrice, decimal? referencePrice, decimal? marketAverage, decimal? marketMedian,
        int comparableCarsCount, string labelTr) =>
        $"İlan fiyatı {listedPrice?.ToString("N0") ?? "-"} TL. Referans {referencePrice?.ToString("N0") ?? "-"} TL (medyan {marketMedian?.ToString("N0") ?? "-"}, ortalama {marketAverage?.ToString("N0") ?? "-"}). Benzer ilan: {comparableCarsCount}. Durum: {labelTr}.";
}
