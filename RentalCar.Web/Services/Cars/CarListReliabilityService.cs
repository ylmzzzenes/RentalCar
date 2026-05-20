using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Web.Services.Cars;

public class CarListReliabilityService : ICarListReliabilityService
{
    private readonly ICarListingReliabilityService _listingReliabilityService;

    public CarListReliabilityService(ICarListingReliabilityService listingReliabilityService)
    {
        _listingReliabilityService = listingReliabilityService;
    }

    public async Task<IReadOnlyDictionary<int, ListingReliabilityResult>> CalculateAsync(
        IReadOnlyList<Car> cars,
        CancellationToken cancellationToken = default)
    {
        if (cars is null || cars.Count == 0)
            return new Dictionary<int, ListingReliabilityResult>();

        return await _listingReliabilityService.CalculateBatchAsync(cars, cancellationToken);
    }
}
