using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Services.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class CarPriceAnalysisOrchestrator : ICarPriceInsightService
{
    private readonly ICarPriceAnalysisService _priceAnalysis;

    public CarPriceAnalysisOrchestrator(ICarPriceAnalysisService priceAnalysis) => _priceAnalysis = priceAnalysis;

    public async Task<CarPriceInsightResult> AnalyzeAsync(
        Car car,
        IReadOnlyList<Car> comparableCars,
        AnalysisEngineType engine = AnalysisEngineType.Hybrid,
        CancellationToken cancellationToken = default)
    {
        var result = await _priceAnalysis.AnalyzeAsync(
            car,
            comparableCars,
            reliabilityScore: null,
            includeNarrative: engine != AnalysisEngineType.RuleBased,
            cancellationToken);

        return PriceAnalysisLegacyMapper.ToInsight(result, engine);
    }
}
