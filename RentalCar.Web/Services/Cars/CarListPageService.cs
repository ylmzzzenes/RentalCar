using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.ViewModels;
using RentalCar.Web.Models.Requests;

namespace RentalCar.Web.Services.Cars;

public class CarListPageService : ICarListPageService
{
    private readonly ICarReadService _carReadService;
    private readonly ICarListFilterService _carListFilterService;
    private readonly ICarListRecommendationService _carListRecommendationService;
    private readonly ICarListReliabilityService _carListReliabilityService;

    public CarListPageService(
        ICarReadService carReadService,
        ICarListFilterService carListFilterService,
        ICarListRecommendationService carListRecommendationService,
        ICarListReliabilityService carListReliabilityService)
    {
        _carReadService = carReadService;
        _carListFilterService = carListFilterService;
        _carListRecommendationService = carListRecommendationService;
        _carListReliabilityService = carListReliabilityService;
    }

    public async Task<CarListViewModel> BuildAsync(
        CarListFilterRequest filter,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var cars = await _carReadService.GetAllAsync(cancellationToken);

        if (!isAdmin)
            cars = cars.Where(x => x.IsApproved).ToList();

        var all = cars;
        var list = await _carListFilterService.ApplyAsync(all, filter, cancellationToken);
        var reliability = await _carListReliabilityService.CalculateAsync(list, cancellationToken);
        var criteriaSummary = filter.ToCriteriaSummary();
        var hasFilterCriteria = filter.HasFilterCriteria();
        var recommendedCars = await _carListRecommendationService.BuildRecommendationsAsync(
            all,
            list,
            isAdmin,
            hasFilterCriteria,
            criteriaSummary,
            maxCount: 6,
            cancellationToken);

        return new CarListViewModel
        {
            Cars = list,
            RecommendedCars = recommendedCars,
            ReliabilityScores = reliability,
            Brand = filter.Brand,
            Model = filter.Model,
            Renk = filter.Renk,
            City = filter.City,
            YakitTuru = filter.YakitTuru?.ToString(),
            Vites = filter.Vites?.ToString(),
            BodyType = filter.BodyType?.ToString(),
            Yil = filter.Yil,
            MinYil = filter.MinYil,
            MaxYil = filter.MaxYil,
            MinKm = filter.MinKm,
            MaxKm = filter.MaxKm,
            MinFiyat = filter.MinFiyat,
            MaxFiyat = filter.MaxFiyat,
            SearchString = filter.SearchString,
            PostedBy = filter.PostedBy
        };
    }
}
