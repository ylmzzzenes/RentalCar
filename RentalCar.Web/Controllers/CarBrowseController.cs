using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Enums;
using RentalCar.Web.Mappers;
using RentalCar.Web.Models.Requests;
using RentalCar.Web.Services.Cars;
using System.Security.Claims;

namespace RentalCar.Web.Controllers
{
    public class CarBrowseController : Controller
    {
        private readonly ICarDetailsPageService _carDetailsPageService;
        private readonly ICarListPageService _carListPageService;
        private readonly ICarDetailsViewModelMapper _carDetailsViewModelMapper;
        private readonly IOptions<PriceAnalysisOptions> _priceAnalysisOptions;
        private readonly IMachineLearningPriceEstimator _mlEstimator;

        public CarBrowseController(
            ICarDetailsPageService carDetailsPageService,
            ICarListPageService carListPageService,
            ICarDetailsViewModelMapper carDetailsViewModelMapper,
            IOptions<PriceAnalysisOptions> priceAnalysisOptions,
            IMachineLearningPriceEstimator mlEstimator)
        {
            _carDetailsPageService = carDetailsPageService;
            _carListPageService = carListPageService;
            _carDetailsViewModelMapper = carDetailsViewModelMapper;
            _priceAnalysisOptions = priceAnalysisOptions;
            _mlEstimator = mlEstimator;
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
        public async Task<IActionResult> Details(
            int id,
            string? engine,
            CancellationToken cancellationToken = default)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isAdmin = User.IsInRole("Admin");
            var mlConfigured = _mlEstimator.IsConfigured;
            var defaultEngine = AnalysisEngineTypeExtensions.ParseOrDefault(_priceAnalysisOptions.Value.DefaultEngine);
            if (defaultEngine == AnalysisEngineType.MachineLearning && !mlConfigured)
                defaultEngine = AnalysisEngineType.Hybrid;

            var selectedEngine = AnalysisEngineTypeExtensions.ParseOrDefault(engine, defaultEngine);
            if (selectedEngine == AnalysisEngineType.MachineLearning && !mlConfigured)
                selectedEngine = AnalysisEngineType.Hybrid;

            var result = await _carDetailsPageService.BuildAsync(
                id,
                userId,
                isAdmin,
                selectedEngine,
                cancellationToken);

            if (result == null)
                return NotFound();

            var model = _carDetailsViewModelMapper.Map(result);
            model.MachineLearningConfigured = _mlEstimator.IsConfigured;

            return View(model);
        }


    }
}
