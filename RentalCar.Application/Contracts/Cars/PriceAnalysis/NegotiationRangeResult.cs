namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

public sealed class NegotiationRangeResult
{
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public string Guidance { get; init; } = string.Empty;
}
