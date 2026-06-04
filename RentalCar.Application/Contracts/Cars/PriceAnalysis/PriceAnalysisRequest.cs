using RentalCar.Application.Contracts.Cars;

namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

public sealed class PriceAnalysisRequest
{
    public int CarId { get; init; }
    public AnalysisEngineType Engine { get; init; } = AnalysisEngineType.Hybrid;
    public bool IncludeNarrative { get; init; } = true;
    public int? ReliabilityScore { get; init; }
}
