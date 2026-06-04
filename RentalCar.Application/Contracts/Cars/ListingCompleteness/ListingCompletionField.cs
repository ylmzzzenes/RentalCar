namespace RentalCar.Application.Contracts.Cars.ListingCompleteness;

public sealed class ListingCompletionField
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string InputType { get; init; } = "text";
    public bool IsCritical { get; init; }
    public string? HelpText { get; init; }
}

public sealed class CompleteListingPlan
{
    public int CarId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int CompletenessScore { get; init; }
    public string CompletenessLabel { get; init; } = string.Empty;
    public IReadOnlyList<ListingCompletionField> Fields { get; init; } = Array.Empty<ListingCompletionField>();
    public IReadOnlyList<string> DescriptionAppendSuggestions { get; init; } = Array.Empty<string>();
}
