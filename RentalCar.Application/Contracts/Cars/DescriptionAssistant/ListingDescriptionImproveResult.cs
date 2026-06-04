namespace RentalCar.Application.Contracts.Cars.DescriptionAssistant;

public sealed class ListingDescriptionImproveResult
{
    public string OriginalDescription { get; init; } = string.Empty;
    public string ImprovedDescription { get; init; } = string.Empty;
    public IReadOnlyList<string> DetectedIssues { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> AddedSuggestions { get; init; } = Array.Empty<string>();
    public string? Warning { get; init; }
    public bool Success { get; init; }
}
