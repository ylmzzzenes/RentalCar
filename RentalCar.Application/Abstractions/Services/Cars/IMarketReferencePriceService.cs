using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface IMarketReferencePriceService
{
    Task<MarketReferenceResult> BuildAsync(Car car, CancellationToken cancellationToken = default);
}
