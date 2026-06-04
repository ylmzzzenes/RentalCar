using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Contracts.Cars.ListingCompleteness;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;
using RentalCar.Web.Mappers;
using RentalCar.Web.Models.Requests;
using RentalCar.Web.ViewModels;
using System.Security.Claims;

namespace RentalCar.Web.Controllers
{
    public class CarManagementController : Controller
    {
        private readonly ICarReadService _carReadService;
        private readonly ICarWriteService _carWriteService;
        private readonly ICarAppService _carAppService;
        private readonly ICarListingReliabilityService _listingReliabilityService;
        private readonly ICarImageStorageService _carImageStorageService;
        private readonly ICreateCarCommandMapper _createCarCommandMapper;
        private readonly ICarListingQualityService _listingQualityService;
        private readonly IListingDescriptionAssistantService _descriptionAssistant;
        private readonly IListingCompletenessService _listingCompletenessService;

        public CarManagementController(
            ICarReadService carReadService,
            ICarWriteService carWriteService,
            ICarAppService carAppService,
            ICarListingReliabilityService listingReliabilityService,
            ICarImageStorageService carImageStorageService,
            ICreateCarCommandMapper createCarCommandMapper,
            ICarListingQualityService listingQualityService,
            IListingDescriptionAssistantService descriptionAssistant,
            IListingCompletenessService listingCompletenessService)
        {
            _carReadService = carReadService;
            _carWriteService = carWriteService;
            _carAppService = carAppService;
            _listingReliabilityService = listingReliabilityService;
            _carImageStorageService = carImageStorageService;
            _createCarCommandMapper = createCarCommandMapper;
            _listingQualityService = listingQualityService;
            _descriptionAssistant = descriptionAssistant;
            _listingCompletenessService = listingCompletenessService;
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken = default)
        {
            var car = await _carReadService.GetByIdAsync(id, cancellationToken);
            if (car == null) return NotFound();
            if (!CanManageListing(car)) return Forbid();

            var plan = await _listingCompletenessService.BuildCompletionPlanAsync(car, cancellationToken);
            if (plan.Fields.Count == 0)
            {
                TempData["CreateSuccess"] = "Bu ilanda tamamlanacak eksik alan kalmadı.";
                return RedirectToAction("Details", "CarBrowse", new { id });
            }

            var vm = new CompleteListingViewModel
            {
                Car = car,
                Plan = plan,
                City = car.City,
                HasAccidentRecord = car.HasAccidentRecord,
                TaxAmount = car.TaxAmount,
                BodyWorkNotes = car.BodyWorkNotes,
                HasServiceHistory = car.HasServiceHistory,
                FullDescription = car.FullDescription ?? car.ShortDescription,
                TrimPackage = car.TrimPackage,
                Color = car.Color,
                SellerType = car.SellerType.ToString(),
                TradeInAccepted = car.TradeInAccepted,
                AppendExpertiseNote = plan.Fields.Any(f => f.Key == "appendExpertiseNote"),
                AppendInspectionNote = plan.Fields.Any(f => f.Key == "appendInspectionNote"),
                AppendTireNote = plan.Fields.Any(f => f.Key == "appendTireNote"),
                AppendWarrantyNote = plan.Fields.Any(f => f.Key == "appendWarrantyNote")
            };
            return View(vm);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(CompleteListingViewModel model, List<IFormFile>? photoUploads, CancellationToken cancellationToken = default)
        {
            var car = await _carReadService.GetByIdAsync(model.Car.Id, cancellationToken);
            if (car == null) return NotFound();
            if (!CanManageListing(car)) return Forbid();

            var update = new CompleteListingUpdate
            {
                CarId = car.Id,
                City = model.City,
                HasAccidentRecord = model.HasAccidentRecord,
                TaxAmount = model.TaxAmount,
                BodyWorkNotes = model.BodyWorkNotes,
                HasServiceHistory = model.HasServiceHistory,
                FullDescription = model.FullDescription,
                TrimPackage = model.TrimPackage,
                Color = model.Color,
                SellerType = model.SellerType,
                TradeInAccepted = model.TradeInAccepted ? true : null,
                AppendExpertiseNote = model.AppendExpertiseNote,
                AppendInspectionNote = model.AppendInspectionNote,
                AppendTireNote = model.AppendTireNote,
                AppendWarrantyNote = model.AppendWarrantyNote
            };

            await _listingCompletenessService.ApplyCompletionAsync(car, update, cancellationToken);

            if (photoUploads is { Count: > 0 })
            {
                var names = await _carImageStorageService.SaveAsync(photoUploads, cancellationToken);
                car.ImageUrls ??= new List<string>();
                foreach (var n in names)
                    if (!car.ImageUrls.Contains(n))
                        car.ImageUrls.Add(n);
            }

            await _carWriteService.UpdateAsync(car, cancellationToken);
            var after = await _listingCompletenessService.AnalyzeAsync(car, cancellationToken);
            TempData["CreateSuccess"] = $"İlan bilgileri güncellendi. Bilgi durumu: {after.CompletenessLabel} ({after.CompletenessScore}/100).";
            return RedirectToAction("Details", "CarBrowse", new { id = car.Id });
        }

        private bool CanManageListing(Car car)
        {
            if (User.IsInRole("Admin")) return true;
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return !string.IsNullOrWhiteSpace(userId) &&
                   string.Equals(car.PostedByUserId, userId, StringComparison.Ordinal);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImproveDescription([FromBody] ImproveDescriptionApiRequest body, CancellationToken cancellationToken = default)
        {
            if (body is null || string.IsNullOrWhiteSpace(body.OriginalDescription))
                return BadRequest(new { success = false, message = "Açıklama metni gerekli." });

            var req = new RentalCar.Application.Contracts.Cars.DescriptionAssistant.ListingDescriptionImproveRequest
            {
                OriginalDescription = body.OriginalDescription,
                Brand = body.Brand,
                Model = body.Model,
                Year = body.Year,
                Mileage = body.Mileage,
                FuelType = body.FuelType,
                Transmission = body.Transmission,
                DamageInfo = body.DamageInfo,
                PaintChangedInfo = body.PaintChangedInfo,
                ServiceHistory = body.ServiceHistory,
                City = body.City,
                Tone = body.Tone
            };

            var result = await _descriptionAssistant.ImproveDescriptionAsync(req, cancellationToken);
            return Json(new
            {
                success = result.Success,
                originalDescription = result.OriginalDescription,
                improvedDescription = result.ImprovedDescription,
                detectedIssues = result.DetectedIssues,
                addedSuggestions = result.AddedSuggestions,
                warning = result.Warning
            });
        }
        [Authorize]
        public IActionResult Index() => View(CreateCarFormDefaults.Create());


        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create([FromForm] CreateCar request,CancellationToken cancellationToken=default)
        {
            if (!ModelState.IsValid)
                return View("Index", request);

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return Challenge();

            var uploads = request.PhotoUploads ?? new List<IFormFile>();
            var fileNames = (await _carImageStorageService.SaveAsync(uploads, cancellationToken)).ToList();
           var command = _createCarCommandMapper.Map(request, userId, fileNames);
            var prepareResult = await _carAppService.PrepareCarForCreateAsync(command, cancellationToken);

            if (!prepareResult.Success)
            {
                var msg = prepareResult.Message ?? "Araç oluşturulamadı.";
                var chunks = msg.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var chunk in chunks)
                {
                    var t = chunk.Trim();
                    if (t.Length == 0) continue;
                    var field = t.Contains("açıklama", StringComparison.OrdinalIgnoreCase)
                        ? nameof(CreateCar.ListingDescription)
                        : string.Empty;
                    ModelState.AddModelError(field, t.EndsWith('.') ? t : t + ".");
                }

                if (ModelState.ErrorCount == 0)
                    ModelState.AddModelError(string.Empty, msg);

                return View("Index", request);
            }


            var newCar = prepareResult.Data;
            newCar.PostedByUserId = userId;
            await _carWriteService.CreateAsync(newCar);
            var reliability = await _listingReliabilityService.CalculateAsync(newCar, HttpContext.RequestAborted);
            var quality = await _listingQualityService.AnalyzeAsync(newCar, HttpContext.RequestAborted);
            TempData["CreateSuccess"] = "Araç ilanı oluşturuldu.";
            TempData["CreateAiSummary"] =
                $"AI Fiyat: {newCar.PredictedPriceMid:N0} TL | Güven: {reliability.Score}/100 — {reliability.TrustLevelTr} | İlan kalitesi: {quality.OverallScore}/100 ({quality.QualityLabelTr})";
            return RedirectToAction("Details", "CarBrowse", new { id = newCar.Id });
        }




        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
        {
            var car = await _carReadService.GetByIdAsync(id, cancellationToken);
            if (car == null) return NotFound();
            return View(car);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Car posted, CancellationToken cancellationToken = default)
        {
            if (!ModelState.IsValid)
                return View(posted);

            var existing = await _carReadService.GetByIdAsync(posted.Id, cancellationToken);
            if (existing == null)
                return NotFound();

            existing.CatalogBrand = posted.CatalogBrand;
            existing.Brand = posted.Brand;
            existing.Series = posted.Series;
            existing.TrimPackage = posted.TrimPackage;
            existing.Model = posted.Model;
            existing.CatalogModelName = posted.Model;
            existing.ModelYear = posted.ModelYear;
            existing.OdometerKm = posted.OdometerKm;
            existing.ListedPrice = posted.ListedPrice;
            existing.Transmission = posted.Transmission;
            existing.TransmissionCode = posted.TransmissionCode;
            existing.FuelType = posted.FuelType;
            existing.EngineDisplacementLiters = posted.EngineDisplacementLiters;
            existing.EnginePowerHp = posted.EnginePowerHp;
            existing.TorqueNm = posted.TorqueNm;
            existing.EngineCode = posted.EngineCode;
            existing.Drivetrain = posted.Drivetrain;
            existing.FuelTankLiters = posted.FuelTankLiters;
            existing.FuelConsumptionLPer100Km = posted.FuelConsumptionLPer100Km;
            existing.BodyType = posted.BodyType;
            existing.BodyStyleLabel = posted.BodyStyleLabel;
            existing.TrimLevelLabel = posted.TrimLevelLabel;
            existing.Color = posted.Color;
            existing.City = posted.City;
            existing.FullDescription = posted.FullDescription;
            existing.ShortDescription = string.IsNullOrWhiteSpace(posted.FullDescription)
                ? posted.ShortDescription
                : (posted.FullDescription!.Length > 160 ? posted.FullDescription[..160] : posted.FullDescription);
            existing.VehicleCondition = posted.VehicleCondition;
            existing.HasAccidentRecord = posted.HasAccidentRecord;
            existing.BodyWorkNotes = posted.BodyWorkNotes;
            existing.HasServiceHistory = posted.HasServiceHistory;
            existing.PreviousOwnerCount = posted.PreviousOwnerCount;
            existing.TaxAmount = posted.TaxAmount;
            existing.TradeInAccepted = posted.TradeInAccepted;
            existing.SellerType = posted.SellerType;
            if (!string.IsNullOrWhiteSpace(posted.PostedByUserId))
                existing.PostedByUserId = posted.PostedByUserId;
            existing.Plate = posted.Plate;
            existing.ImageUrls = posted.ImageUrls;
            existing.ModifiedOn = DateTime.Now;

            await _carWriteService.UpdateAsync(existing, cancellationToken);

            return RedirectToAction("List", "CarBrowse");
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
        {
            var car = await _carReadService.GetByIdAsync(id, cancellationToken);
            if (car == null) return NotFound();
            return View(car);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirm(int id, CancellationToken cancellationToken = default)
        {
            var success = await _carWriteService.DeleteAsync(id, cancellationToken);
            if (!success) return NotFound();
            return RedirectToAction("List", "CarBrowse");
        }

       
    }
}
