using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface ICarPriceAnalysisService
{
    Task<PriceAnalysisResult> AnalyzeAsync(PriceAnalysisRequest request, CancellationToken cancellationToken = default);

    Task<PriceAnalysisResult> AnalyzeAsync(
        Car car,
        IReadOnlyList<Car>? preloadedSimilarCars = null,
        int? reliabilityScore = null,
        bool includeNarrative = true,
        CancellationToken cancellationToken = default);
}
