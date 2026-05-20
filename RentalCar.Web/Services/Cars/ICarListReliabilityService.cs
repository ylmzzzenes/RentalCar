using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Web.Services.Cars;

public interface ICarListReliabilityService
{
    Task<IReadOnlyDictionary<int, ListingReliabilityResult>> CalculateAsync(
        IReadOnlyList<Car> cars,
        CancellationToken cancellationToken = default);
}
