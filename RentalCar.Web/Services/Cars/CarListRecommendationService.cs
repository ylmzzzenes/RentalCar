using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Web.Services.Cars;

public class CarListRecommendationService : ICarListRecommendationService
{
    private readonly ICarInteractionService _carInteractionService;

    public CarListRecommendationService(ICarInteractionService carInteractionService)
    {
        _carInteractionService = carInteractionService;
    }

    public async Task<List<Car>> BuildRecommendationsAsync(
        IEnumerable<Car> allCars,
        IEnumerable<Car> listedCars,
        bool isAdmin,
        bool hasFilterCriteria,
        string criteriaSummary,
        int maxCount = 6,
        CancellationToken cancellationToken = default)
    {
        if (!hasFilterCriteria)
            return new List<Car>();

        var all = allCars?.ToList() ?? new List<Car>();
        var listed = listedCars?.ToList() ?? new List<Car>();
        var listedIds = listed.Select(c => c.Id).ToHashSet();

        var recommendationCandidates = all
            .Where(c => isAdmin || c.IsApproved)
            .Where(c => !listedIds.Contains(c.Id))
            .ToList();

        if (recommendationCandidates.Count == 0)
            return new List<Car>();

        var recommendations = await _carInteractionService.RecommendByCriteriaAsync(
            recommendationCandidates,
            criteriaSummary ?? string.Empty,
            maxCount,
            cancellationToken);

        return recommendations ?? new List<Car>();
    }
}
