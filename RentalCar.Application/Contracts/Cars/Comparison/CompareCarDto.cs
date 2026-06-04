namespace RentalCar.Application.Contracts.Cars.Comparison;

public sealed class CompareCarDto
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? ImageUrl { get; init; }
    public string? Brand { get; init; }
    public string? Model { get; init; }
    public int? ModelYear { get; init; }
    public decimal? ListedPrice { get; init; }
    public int? OdometerKm { get; init; }
    public string? FuelType { get; init; }
    public string? Transmission { get; init; }
    public string? City { get; init; }
    public decimal? PredictedPrice { get; init; }
    public string? PriceLabel { get; init; }
    public int? ReliabilityScore { get; init; }
    public int? CompletenessScore { get; init; }
    public double? AverageRating { get; init; }
    public string? EngineInfo { get; init; }
    public string? BodyType { get; init; }
    public string? Color { get; init; }
    public string? TrimPackage { get; init; }
    public string? TramerInfo { get; init; }
    public string? BodyWorkNotes { get; init; }
    public string? ServiceHistory { get; init; }
    public decimal PricePerformanceScore { get; set; }
}
