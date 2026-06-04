using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public sealed class EnginePriceAnalysisBundle
{
    public PriceAnalysisResult PriceAnalysis { get; init; } = new();
    public CarPriceInsightResult? PriceInsight { get; init; }
}

public interface IEngineScopedPriceAnalysisService
{
    Task<EnginePriceAnalysisBundle> AnalyzeAsync(
        Car car,
        IReadOnlyList<Car> similarCars,
        int? reliabilityScore,
        AnalysisEngineType engine,
        CancellationToken cancellationToken = default);
}
