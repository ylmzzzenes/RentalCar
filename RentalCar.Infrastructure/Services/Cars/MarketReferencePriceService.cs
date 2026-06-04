using Microsoft.EntityFrameworkCore;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;
using RentalCar.Infrastructure.Persistence.Context;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class MarketReferencePriceService : IMarketReferencePriceService
{
    private readonly RentalCarContext _context;

    public MarketReferencePriceService(RentalCarContext context) => _context = context;

    public async Task<MarketReferenceResult> BuildAsync(Car car, CancellationToken cancellationToken = default)
    {
        var strict = await QuerySimilarAsync(car, yearDelta: 2, kmDelta: 30_000, requireFuel: true, requireTransmission: true, cancellationToken);
        if (strict.Count >= 3)
            return BuildStats(strict, "Marka+model, yıl±2, km±30.000, yakıt ve vites eşleşmesi", null);

        var relaxed1 = await QuerySimilarAsync(car, yearDelta: 3, kmDelta: 50_000, requireFuel: true, requireTransmission: true, cancellationToken);
        if (relaxed1.Count >= 3)
            return BuildStats(relaxed1, "Marka+model, yıl±3, km±50.000", "Strict filtrede yeterli ilan yoktu; kriterler gevşetildi.");

        var relaxed2 = await QuerySimilarAsync(car, yearDelta: 4, kmDelta: 80_000, requireFuel: false, requireTransmission: false, cancellationToken);
        if (relaxed2.Count >= 1)
            return BuildStats(relaxed2, "Marka+model, yıl±4", "Yakıt/vites filtresi kaldırıldı; benzer ilan sayısı sınırlı.");

        return new MarketReferenceResult
        {
            SimilarListingCount = 0,
            ReferenceSource = ReferencePriceSources.InsufficientData,
            UsedCriteria = "Benzer onaylı ilan bulunamadı",
            IsMarketReferenceWeak = true,
            ConfidenceLevel = PriceConfidenceLevel.Low
        };
    }

    private async Task<List<decimal>> QuerySimilarAsync(
        Car car,
        int yearDelta,
        int kmDelta,
        bool requireFuel,
        bool requireTransmission,
        CancellationToken ct)
    {
        var brand = (car.CatalogBrand ?? car.Brand ?? "").Trim();
        var model = (car.CatalogModelName ?? car.Model ?? "").Trim();
        if (brand.Length == 0) return new List<decimal>();

        var q = _context.Cars.AsNoTracking()
            .Where(c => c.Id != car.Id && c.IsApproved && c.ListedPrice > 0);

        var brandLower = brand.ToLowerInvariant();
        q = q.Where(c =>
            (c.CatalogBrand != null && c.CatalogBrand.ToLower().Contains(brandLower)) ||
            (c.Brand != null && c.Brand.ToLower().Contains(brandLower)));

        if (model.Length >= 2)
        {
            var modelLower = model.ToLowerInvariant();
            q = q.Where(c =>
                (c.CatalogModelName != null && c.CatalogModelName.ToLower().Contains(modelLower)) ||
                (c.Model != null && c.Model.ToLower().Contains(modelLower)));
        }

        if (car.ModelYear.HasValue)
        {
            var y = car.ModelYear.Value;
            q = q.Where(c => c.ModelYear >= y - yearDelta && c.ModelYear <= y + yearDelta);
        }

        if (car.OdometerKm.HasValue)
        {
            var km = car.OdometerKm.Value;
            q = q.Where(c => c.OdometerKm >= km - kmDelta && c.OdometerKm <= km + kmDelta);
        }

        if (requireFuel && car.FuelType != FuelType.None)
        {
            var fuel = car.FuelType;
            q = q.Where(c => (c.FuelType & fuel) == fuel);
        }

        if (requireTransmission && car.Transmission != Gear.None)
        {
            var gear = car.Transmission;
            q = q.Where(c => c.Transmission == gear);
        }

        if (!string.IsNullOrWhiteSpace(car.City))
        {
            var city = car.City.Trim();
            q = q.Where(c => c.City != null && c.City.Contains(city));
        }

        var prices = await q.Select(c => c.ListedPrice!.Value).Take(80).ToListAsync(ct);
        return prices.Where(p => p > 0).ToList();
    }

    private static MarketReferenceResult BuildStats(List<decimal> prices, string usedCriteria, string? relaxed)
    {
        var sorted = prices.OrderBy(x => x).ToList();
        var count = sorted.Count;
        var median = CalculateMedian(sorted);
        var average = sorted.Average();
        var trimmed = CalculateTrimmedMean(sorted);
        var q1 = CalculatePercentile(sorted, 0.25);
        var q3 = CalculatePercentile(sorted, 0.75);
        var reference = trimmed ?? median ?? average;
        var weak = count < 3;
        var confidence = count >= 10 ? PriceConfidenceLevel.High
            : count >= 3 ? PriceConfidenceLevel.Medium
            : PriceConfidenceLevel.Low;

        return new MarketReferenceResult
        {
            SimilarListingCount = count,
            MedianPrice = median,
            AveragePrice = average,
            TrimmedMeanPrice = trimmed,
            MinPrice = sorted.First(),
            MaxPrice = sorted.Last(),
            Q1Price = q1,
            Q3Price = q3,
            ReferencePrice = reference,
            ReferenceSource = ReferencePriceSources.SimilarListingMedian,
            UsedCriteria = usedCriteria,
            RelaxedCriteria = relaxed,
            IsMarketReferenceWeak = weak,
            ConfidenceLevel = confidence
        };
    }

    private static decimal? CalculateMedian(List<decimal> sorted)
    {
        if (sorted.Count == 0) return null;
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 0
            ? (sorted[mid - 1] + sorted[mid]) / 2m
            : sorted[mid];
    }

    private static decimal? CalculateTrimmedMean(List<decimal> sorted)
    {
        if (sorted.Count < 5) return null;
        var trimmed = sorted.Skip(1).Take(sorted.Count - 2).ToList();
        return trimmed.Count > 0 ? trimmed.Average() : null;
    }

    private static decimal? CalculatePercentile(List<decimal> sorted, double percentile)
    {
        if (sorted.Count == 0) return null;
        var index = (int)Math.Floor((sorted.Count - 1) * percentile);
        return sorted[Math.Clamp(index, 0, sorted.Count - 1)];
    }
}
