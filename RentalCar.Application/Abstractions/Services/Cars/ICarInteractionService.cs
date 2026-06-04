using RentalCar.Application.Dtos.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars
{
    public interface ICarInteractionService
    {
        Task<CarDetailsDto?> GetCarDetailAsync(int CarId, string? userId, bool isAdmin, CancellationToken cancellationToken = default);
        Task ToggledFavoriteAsync(int carId, string userId, CancellationToken cancellationToken = default);
        Task RateAsync(int carId, string userId, int score, CancellationToken cancellationToken = default);
        Task AddCommentAsync(int carId, string userId, string content, CancellationToken cancellationToken = default);
        Task<List<Car>> RecommendByCriteriaAsync(
            List<Car> candidates,
            string criteriaSummary,
            int maxCount = 6,
            CancellationToken cancellationToken = default);

        Task<List<Car>> RecommendFromFavoritesAsync(
            List<Car> favorites,
            List<Car> candidates,
            int maxCount = 6,
            CancellationToken cancellationToken = default);

    }
}
