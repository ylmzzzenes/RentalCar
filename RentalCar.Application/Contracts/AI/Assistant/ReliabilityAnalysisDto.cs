namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class ReliabilityAnalysisDto
{
    public int CarId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Score { get; set; }
    public string Label { get; set; } = string.Empty;
    public IReadOnlyList<string> RiskFactors { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> PositiveFactors { get; set; } = Array.Empty<string>();
    public string Summary { get; set; } = string.Empty;
}
