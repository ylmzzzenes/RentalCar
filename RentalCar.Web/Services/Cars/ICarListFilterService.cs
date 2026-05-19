using RentalCar.Domain.Entities;
using RentalCar.Web.Models.Requests;

namespace RentalCar.Web.Services.Cars;

public interface ICarListFilterService
{
    Task<List<Car>> ApplyAsync(
        IEnumerable<Car> cars,
        CarListFilterRequest filter,
        CancellationToken cancellationToken = default);
}
