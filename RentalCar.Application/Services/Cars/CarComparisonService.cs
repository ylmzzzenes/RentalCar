using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.Comparison;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;

namespace RentalCar.Application.Services.Cars;

public sealed class CarComparisonService : ICarComparisonService
{
    private readonly ICarReadService _carRead;
    private readonly ICarListingReliabilityService _reliability;
    private readonly IListingCompletenessService _completeness;
    private readonly ICarPriceAnalysisService _priceAnalysis;

    public CarComparisonService(
        ICarReadService carRead,
        ICarListingReliabilityService reliability,
        IListingCompletenessService completeness,
        ICarPriceAnalysisService priceAnalysis)
    {
        _carRead = carRead;
        _reliability = reliability;
        _completeness = completeness;
        _priceAnalysis = priceAnalysis;
    }

    public async Task<CarComparisonResult> CompareAsync(IReadOnlyList<int> carIds, CancellationToken cancellationToken = default)
    {
        var ids = carIds?.Where(id => id > 0).Distinct().Take(4).ToList() ?? [];
        if (ids.Count < 2)
            return new CarComparisonResult { Summary = "Karşılaştırma için en az 2 araç gerekir." };

        var dtos = new List<CompareCarDto>();
        foreach (var id in ids)
        {
            var car = await _carRead.GetByIdAsync(id, cancellationToken);
            if (car == null) continue;
            var rel = await _reliability.CalculateAsync(car, cancellationToken);
            var comp = await _completeness.AnalyzeAsync(car, cancellationToken);
            var price = await _priceAnalysis.AnalyzeAsync(car, null, rel.Score, includeNarrative: false, cancellationToken);
            dtos.Add(MapCar(car, rel.Score, comp.CompletenessScore, price.PriceLabel, price.PredictedPrice));
        }

        if (dtos.Count < 2)
            return new CarComparisonResult { Summary = "Karşılaştırılacak geçerli araç bulunamadı." };

        NormalizePricePerformance(dtos);

        var lowestPrice = dtos.Where(c => c.ListedPrice is > 0).MinBy(c => c.ListedPrice);
        var lowestKm = dtos.Where(c => c.OdometerKm is > 0).MinBy(c => c.OdometerKm);
        var newest = dtos.Where(c => c.ModelYear is > 0).MaxBy(c => c.ModelYear);
        var highestRel = dtos.Where(c => c.ReliabilityScore is > 0).MaxBy(c => c.ReliabilityScore);
        var bestValue = dtos.MaxBy(c => c.PricePerformanceScore);

        var warnings = new List<string>();
        foreach (var c in dtos)
        {
            if (c.CompletenessScore is < 55)
                warnings.Add($"{c.Title}: ilan bilgisi eksik (skor {c.CompletenessScore})");
            if (c.ReliabilityScore is < 50)
                warnings.Add($"{c.Title}: güven skoru düşük ({c.ReliabilityScore})");
        }

        var summary = $"Karşılaştırmada {dtos.Count} araç değerlendirildi.";
        var recommendation = bestValue != null
            ? $"Fiyat/performans açısından {bestValue.Title} öne çıkıyor; yine de ekspertiz ve tramer kontrolü önerilir."
            : "Araçları fiyat, kilometre ve güven skorlarına göre yan yana inceleyin.";

        return new CarComparisonResult
        {
            Cars = dtos,
            BestValueCarId = bestValue?.Id,
            LowestPriceCarId = lowestPrice?.Id,
            LowestMileageCarId = lowestKm?.Id,
            NewestCarId = newest?.Id,
            HighestReliabilityCarId = highestRel?.Id,
            Summary = summary,
            Warnings = warnings.Take(5).ToList(),
            Recommendation = recommendation
        };
    }

    private static CompareCarDto MapCar(Car car, int reliability, int completeness, string? priceLabel, decimal? predicted)
    {
        var img = car.ImageUrls?.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
        var tramer = car.HasAccidentRecord switch
        {
            1 => car.TaxAmount is > 0 ? $"Var (tutar: {car.TaxAmount:N0} TL)" : "Var",
            0 => "Yok",
            _ => "Belirtilmedi"
        };
        var service = car.HasServiceHistory switch
        {
            1 => "Var",
            0 => "Yok",
            _ => "Belirtilmedi"
        };

        return new CompareCarDto
        {
            Id = car.Id,
            Title = $"{car.CatalogBrand ?? car.Brand} {car.CatalogModelName ?? car.Model}".Trim(),
            ImageUrl = img,
            Brand = car.CatalogBrand ?? car.Brand,
            Model = car.CatalogModelName ?? car.Model,
            ModelYear = car.ModelYear,
            ListedPrice = car.ListedPrice,
            OdometerKm = car.OdometerKm,
            FuelType = car.FuelType.ToString(),
            Transmission = car.Transmission.ToString(),
            City = car.City,
            PredictedPrice = predicted,
            PriceLabel = priceLabel,
            ReliabilityScore = reliability,
            CompletenessScore = completeness,
            EngineInfo = car.EnginePowerHp is > 0 ? $"{car.EnginePowerHp} HP" : car.EngineDisplacementLiters?.ToString(),
            BodyType = car.BodyStyleLabel ?? car.BodyType.ToString(),
            Color = car.Color,
            TrimPackage = car.TrimPackage ?? car.TrimLevelLabel,
            TramerInfo = tramer,
            BodyWorkNotes = string.IsNullOrWhiteSpace(car.BodyWorkNotes) ? "Belirtilmedi" : car.BodyWorkNotes,
            ServiceHistory = service,
            PricePerformanceScore = 0
        };
    }

    private static void NormalizePricePerformance(List<CompareCarDto> cars)
    {
        var maxYear = cars.Max(c => c.ModelYear ?? 0);
        var minKm = cars.Where(c => c.OdometerKm is > 0).Select(c => c.OdometerKm!.Value).DefaultIfEmpty(0).Min();
        var maxPrice = cars.Where(c => c.ListedPrice is > 0).Select(c => c.ListedPrice!.Value).DefaultIfEmpty(1).Max();

        foreach (var c in cars)
        {
            var rel = (c.ReliabilityScore ?? 50) / 100.0;
            var comp = (c.CompletenessScore ?? 50) / 100.0;
            var year = maxYear > 0 && c.ModelYear is > 0 ? c.ModelYear.Value / (double)maxYear : 0.5;
            var km = c.OdometerKm is > 0 && minKm > 0 ? minKm / (double)c.OdometerKm.Value : 0.5;
            var price = c.ListedPrice is > 0 && maxPrice > 0 ? 1.0 - ((double)c.ListedPrice.Value / (double)maxPrice) * 0.5 : 0.5;
            c.PricePerformanceScore = (decimal)((rel * 0.35 + comp * 0.20 + year * 0.15 + km * 0.15 + price * 0.15) * 100);
        }
    }
}
