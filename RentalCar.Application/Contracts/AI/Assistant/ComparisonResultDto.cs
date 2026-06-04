namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class ComparisonResultDto
{
    public string Summary { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public string? LlmNarrative { get; set; }
    public List<CompareCarSummaryDto> Cars { get; set; } = new();
    public int? BestValueCarId { get; set; }
}

public sealed class CompareCarSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal? ListedPrice { get; set; }
    public int? OdometerKm { get; set; }
    public int? ReliabilityScore { get; set; }
}
