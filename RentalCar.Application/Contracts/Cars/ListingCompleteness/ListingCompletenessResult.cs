namespace RentalCar.Application.Contracts.Cars.ListingCompleteness;

public sealed class ListingCompletenessResult
{
    public int CarId { get; init; }
    public int CompletenessScore { get; init; }
    public string CompletenessLabel { get; init; } = "Orta";
    public IReadOnlyList<string> MissingCriticalFields { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> MissingOptionalFields { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> PositiveFields { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public string Summary { get; init; } = string.Empty;
    public IReadOnlyList<string> Suggestions { get; init; } = Array.Empty<string>();
}
