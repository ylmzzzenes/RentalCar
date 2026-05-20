using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using RentalCar.Domain.Enums;
using RentalCar.Models;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;

namespace RentalCar.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ICarReadService _carReadService;
    private readonly ICarAppService _carAppService;

    public HomeController(
        ICarReadService carReadService,
        ICarAppService carAppService)
    {
        _carReadService = carReadService;
        _carAppService = carAppService;
    }
    [AllowAnonymous]
    [HttpGet]
    public IActionResult ValidationAspectSuccessTest()
    {
        try
        {
            var request = new CreateCarRequest
            {
                Brand = "Toyota",
                Model = "Corolla",
                PricePerDay = 2500,
                Year = 2022,
                FuelType = "Benzin",
                Transmission = "Otomatik"
            };

            var result = _carAppService.Create(request);

            return Content($"Success: {result.Success}, Message: {result.Message}");
        }
        catch (Exception ex)
        {
            return Content($"HATA: {ex.GetType().Name} - {ex.Message}");
        }
    }
    [AllowAnonymous]
    [HttpGet]
    public IActionResult ValidationAspectBusinessRuleTest()
    {
        var request = new CreateCarRequest
        {
            Brand = "Admin",
            Model = "Corolla",
            PricePerDay = 2500,
            Year = 2022,
            FuelType = "Benzin",
            Transmission = "Otomatik"
        };

        var result = _carAppService.Create(request);

        return Content($"Success: {result.Success}, Message: {result.Message}");
    }
    [AllowAnonymous]
    [HttpGet]
    public IActionResult ValidationAspectValidationTest()
    {
        var request = new CreateCarRequest
        {
            Brand = "",
            Model = "",
            PricePerDay = 0,
            Year = 1900,
            FuelType = "",
            Transmission = ""
        };

        var result = _carAppService.Create(request);

        return Content($"Success: {result.Success}, Message: {result.Message}");
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var vitrinArabalar = await _carReadService.GetRandomAsync(5, cancellationToken);
        return View(vitrinArabalar);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult About()
    {
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    [Route("Home/Error")]
    public IActionResult Error()
    {
        var exceptionFeature = HttpContext.Features.Get<IExceptionHandlerFeature>();

        var model = new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            Message = HttpContext.Items["ExceptionMessage"] as string
                      ?? exceptionFeature?.Error?.Message
                        ?? "Beklenmeyen bir hata olustu."
        };
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult List(
        string? brand,
        string? model,
        string? renk,
        FuelType? yakitTuru,
        Gear? vites,
        BodyType? bodyType,
        int? yil,
        string? imageUrl,
        string? searchString)
    {
        return RedirectToAction("List", "CarBrowse", new
        {
            brand,
            model,
            renk,
            yakitTuru,
            vites,
            bodyType,
            yil,
            searchString
        });
    }
}
