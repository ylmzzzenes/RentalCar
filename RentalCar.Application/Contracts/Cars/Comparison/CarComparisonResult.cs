namespace RentalCar.Application.Contracts.Cars.Comparison;

public sealed class CarComparisonResult
{
    public IReadOnlyList<CompareCarDto> Cars { get; init; } = Array.Empty<CompareCarDto>();
    public int? BestValueCarId { get; init; }
    public int? LowestPriceCarId { get; init; }
    public int? LowestMileageCarId { get; init; }
    public int? NewestCarId { get; init; }
    public int? HighestReliabilityCarId { get; init; }
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public string Recommendation { get; init; } = string.Empty;
    public string? LlmNarrative { get; init; }
}
