namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

/// <summary>ML veya piyasa (kural) katmanının tek başına değerlendirmesi.</summary>
public sealed record PricePerspectiveSnapshot
{
    public decimal? ReferencePrice { get; init; }
    public decimal? DifferenceAmount { get; init; }
    public decimal? DifferencePercent { get; init; }
    public string Label { get; init; } = "Belirsiz";
    public string Severity { get; init; } = "neutral";
    public string SourceDescription { get; init; } = string.Empty;
}
