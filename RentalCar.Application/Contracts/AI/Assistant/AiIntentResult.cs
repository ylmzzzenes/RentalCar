namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class AiIntentResult
{
    public AiAssistantIntent Intent { get; init; }
    public string? SearchQuery { get; init; }
    public string? City { get; init; }
    public string? FuelType { get; init; }
    public string? VehicleType { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public int? MinYear { get; init; }
    public int? MaxYear { get; init; }
    public int? MaxKm { get; init; }
    public string? CarNameHint { get; init; }
}
