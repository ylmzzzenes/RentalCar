using Microsoft.AspNetCore.Mvc;
using RentalCar.Application.Abstractions.Services.Cars;

namespace RentalCar.Web.Controllers;

public class CarCompareController : Controller
{
    private readonly ICarComparisonService _comparison;
    private readonly ICarComparisonNarrativeService _narrative;

    public CarCompareController(ICarComparisonService comparison, ICarComparisonNarrativeService narrative)
    {
        _comparison = comparison;
        _narrative = narrative;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Data(string ids, CancellationToken cancellationToken)
    {
        var carIds = ParseIds(ids);
        if (carIds.Count < 2)
            return Json(new { success = false, message = "En az 2 araç ID gerekir." });

        var result = await _comparison.CompareAsync(carIds, cancellationToken);
        var narrative = await _narrative.GenerateNarrativeAsync(result, cancellationToken);

        return Json(new { success = true, data = result, llmNarrative = narrative });
    }

    private static List<int> ParseIds(string? ids)
    {
        if (string.IsNullOrWhiteSpace(ids)) return [];
        return ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .Take(4)
            .ToList();
    }
}
