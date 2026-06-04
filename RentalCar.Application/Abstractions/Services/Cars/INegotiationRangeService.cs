using RentalCar.Application.Contracts.Cars.PriceAnalysis;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface INegotiationRangeService
{
    NegotiationRangeResult Resolve(
        decimal? listedPrice,
        decimal? referencePrice,
        string priceLabel);
}
