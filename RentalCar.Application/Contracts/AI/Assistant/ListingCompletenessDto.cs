namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class ListingCompletenessDto
{
    public int CarId { get; set; }
    public int CompletenessScore { get; set; }
    public string CompletenessLabel { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<string> MissingCriticalFields { get; set; } = new();
    public List<string> MissingOptionalFields { get; set; } = new();
    public List<string> PositiveFields { get; set; } = new();
}
