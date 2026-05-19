using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;
using RentalCar.Infrastructure.Services.Cars;
using RentalCar.ViewModels;
using RentalCar.Web.Models.Requests;
using RentalCar.Web.Services.Cars;
using System.Security.Claims;

namespace RentalCar.Web.Controllers
{
    public class CarBrowseController : Controller
    {
        private readonly CarServices _carsServices;
        private readonly ICarInteractionService _carInteractionService;
        private readonly ICarListingReliabilityService _listingReliabilityService;
        private readonly ICarListingInsightService _listingInsightService;
        private readonly ICarDetailsPageService _carDetailsPageService;
        private readonly ICarListPageService _carListPageService;
        private readonly ICarListFilterService _carListFilterService;

        public CarBrowseController(
            CarServices carsServices,
            ICarInteractionService carInteractionService,
            ICarListingReliabilityService listingReliabilityService,
            ICarListingInsightService listingInsightService,
            ICarDetailsPageService carDetailsPageService,
            ICarListPageService carListPageService,
            ICarListFilterService carListFilterService)
        {
            _carsServices = carsServices;
            _carInteractionService = carInteractionService;
            _listingReliabilityService = listingReliabilityService;
            _listingInsightService = listingInsightService;
            _carDetailsPageService = carDetailsPageService;
            _carListPageService = carListPageService;
            _carListFilterService = carListFilterService;
        }
    
        [HttpGet]
        public IActionResult Get(int id)
        {
            return RedirectToAction("Details", "CarBrowse", new { id });
        }


        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> List(
        string? brand,
        string? model,
        string? renk,
        string? city,
        FuelType? yakitTuru,
        Gear? vites,
        BodyType? bodyType,
        int? yil,
        int? minYil,
        int? maxYil,
        int? minKm,
        int? maxKm,
        decimal? minFiyat,
        decimal? maxFiyat,
        string? searchString,
        string? postedBy,
        CancellationToken cancellationToken = default)
        {
            var isAdmin = User.IsInRole("Admin");

            var result = await _carListPageService.BuildAsync(isAdmin, cancellationToken);

            var all = result.Cars;

            var filter = new CarListFilterRequest
            {
                Brand = brand,
                Model = model,
                Renk = renk,
                City = city,
                YakitTuru = yakitTuru,
                Vites = vites,
                BodyType = bodyType,
                Yil = yil,
                MinYil = minYil,
                MaxYil = maxYil,
                MinKm = minKm,
                MaxKm = maxKm,
                MinFiyat = minFiyat,
                MaxFiyat = maxFiyat,
                SearchString = searchString,
                PostedBy = postedBy
            };

            var list = await _carListFilterService.ApplyAsync(all, filter, cancellationToken);
            var reliability = await _listingReliabilityService.CalculateBatchAsync(list, cancellationToken);

            var criteriaSummary =
                $"marka:{brand ?? "-"}, model:{model ?? "-"}, renk:{renk ?? "-"}, sehir:{city ?? "-"}, yakit:{yakitTuru?.ToString() ?? "-"}, vites:{vites?.ToString() ?? "-"}, kasa:{bodyType?.ToString() ?? "-"}, yil:{yil?.ToString() ?? "-"}, minYil:{minYil?.ToString() ?? "-"}, maxYil:{maxYil?.ToString() ?? "-"}, minKm:{minKm?.ToString() ?? "-"}, maxKm:{maxKm?.ToString() ?? "-"}, minFiyat:{minFiyat?.ToString() ?? "-"}, maxFiyat:{maxFiyat?.ToString() ?? "-"}, arama:{searchString ?? "-"}";
            var hasFilterCriteria =
                !string.IsNullOrWhiteSpace(searchString) ||
                !string.IsNullOrWhiteSpace(brand) ||
                !string.IsNullOrWhiteSpace(model) ||
                !string.IsNullOrWhiteSpace(renk) ||
                !string.IsNullOrWhiteSpace(city) ||
                yakitTuru.HasValue || vites.HasValue || bodyType.HasValue ||
                yil.HasValue || minYil.HasValue || maxYil.HasValue ||
                minKm.HasValue || maxKm.HasValue ||
                minFiyat.HasValue || maxFiyat.HasValue;

            var recommendationCandidates = all
                .Where(c => User.IsInRole("Admin") || c.IsApproved)
                .Where(c => list.All(x => x.Id != c.Id))
                .ToList();
            ViewBag.RecommendedCars = hasFilterCriteria
                ? await _carInteractionService.RecommendByCriteriaAsync(recommendationCandidates, criteriaSummary, maxCount: 6, cancellationToken)
                : new List<Car>();

            ViewBag.Brand = brand;
            ViewBag.Model = model;
            ViewBag.Renk = renk;
            ViewBag.City = city;
            ViewBag.YakitTuru = yakitTuru?.ToString();
            ViewBag.Vites = vites?.ToString();
            ViewBag.BodyType = bodyType?.ToString();
            ViewBag.Yil = yil;
            ViewBag.MinYil = minYil;
            ViewBag.MaxYil = maxYil;
            ViewBag.MinKm = minKm;
            ViewBag.MaxKm = maxKm;
            ViewBag.MinFiyat = minFiyat;
            ViewBag.MaxFiyat = maxFiyat;
            ViewBag.SearchString = searchString;
            ViewBag.PostedBy = postedBy;
            ViewBag.ReliabilityScores = reliability;
            return View(list);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");

            var result = await _carDetailsPageService.BuildAsync(
                id,
                userId,
                isAdmin,
                cancellationToken);

            if (result == null)
                return NotFound();
          

            var model = new CarDetailsViewModel
            {
                Car = result.Car,
                Seller = result.Seller,
                SimilarCars = result.SimilarCars,
                ListingInsights = result.ListingInsights,
                RecommendedCars = result.RecommendedCars,
                Comments = result.Comments,
                AverageRating = result.AverageRating,
                RatingCount = result.RatingCount,
                CurrentUserRating = result.CurrentUserRating,
                IsFavorite = result.IsFavorite,
                ReliabilityScore = result.ReliabilityScore,
                ReliabilityLabel = result.ReliabilityLabel,
                ReliabilityTrustLevelTr = result.ReliabilityTrustLevelTr,
                ReliabilityExplanation = result.ReliabilityExplanation,
                ReliabilityFactors = result.ReliabilityFactors
            };

            return View(model);
        }


    }
}
