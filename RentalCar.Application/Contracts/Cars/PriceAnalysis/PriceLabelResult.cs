namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

public sealed class PriceLabelResult
{
    public string Label { get; init; } = "Belirsiz";
    public string Severity { get; init; } = "neutral";
    public string Explanation { get; init; } = string.Empty;
}
