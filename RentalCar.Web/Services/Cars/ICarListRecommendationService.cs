using RentalCar.Domain.Entities;

namespace RentalCar.Web.Services.Cars;

public interface ICarListRecommendationService
{
    Task<List<Car>> BuildRecommendationsAsync(
        IEnumerable<Car> allCars,
        IEnumerable<Car> listedCars,
        bool isAdmin,
        bool hasFilterCriteria,
        string criteriaSummary,
        int maxCount = 6,
        CancellationToken cancellationToken = default);
}
