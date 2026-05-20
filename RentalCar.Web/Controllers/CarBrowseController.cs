using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Domain.Enums;
using RentalCar.ViewModels;
using RentalCar.Web.Models.Requests;
using RentalCar.Web.Services.Cars;
using System.Security.Claims;

namespace RentalCar.Web.Controllers
{
    public class CarBrowseController : Controller
    {
        private readonly ICarDetailsPageService _carDetailsPageService;
        private readonly ICarListPageService _carListPageService;

        public CarBrowseController(
            ICarDetailsPageService carDetailsPageService,
            ICarListPageService carListPageService)
        {
            _carDetailsPageService = carDetailsPageService;
            _carListPageService = carListPageService;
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

            var viewModel = await _carListPageService.BuildAsync(filter, isAdmin, cancellationToken);

            return View(viewModel);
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
