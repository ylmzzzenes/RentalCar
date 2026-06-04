namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class CarAssistantDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }
    public decimal? Price { get; set; }
    public int? Mileage { get; set; }
    public string? FuelType { get; set; }
    public string? Transmission { get; set; }
    public string? City { get; set; }
    public string? ImageUrl { get; set; }
    public string DetailUrl { get; set; } = string.Empty;
    public int? ReliabilityScore { get; set; }
    public decimal? PredictedPrice { get; set; }
}
