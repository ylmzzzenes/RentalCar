using Microsoft.EntityFrameworkCore;
using RentalCar.Application.Contracts.AI.Assistant;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;
using RentalCar.Infrastructure.Persistence.Context;

namespace RentalCar.Infrastructure.AI.Assistant;

public sealed class AiCarQueryService
{
    private readonly RentalCarContext _context;

    public AiCarQueryService(RentalCarContext context) => _context = context;

    public async Task<List<Car>> ListRecentAsync(int take, CancellationToken ct)
    {
        return await _context.Cars.AsNoTracking()
            .Where(x => x.IsApproved)
            .OrderByDescending(x => x.CreatedOn)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<List<Car>> SearchAsync(AiIntentResult intent, int take, CancellationToken ct)
    {
        var q = _context.Cars.AsNoTracking().Where(x => x.IsApproved);

        if (!string.IsNullOrWhiteSpace(intent.City))
        {
            var c = intent.City.Trim();
            q = q.Where(x => x.City != null && x.City.Contains(c));
        }

        if (intent.MinPrice.HasValue)
            q = q.Where(x => (x.ListedPrice ?? x.DailyPrice) >= intent.MinPrice.Value);
        if (intent.MaxPrice.HasValue)
            q = q.Where(x => (x.ListedPrice ?? x.DailyPrice) <= intent.MaxPrice.Value);

        if (!string.IsNullOrWhiteSpace(intent.FuelType))
        {
            var fuel = ParseFuel(intent.FuelType);
            if (fuel != FuelType.None)
                q = q.Where(x => (x.FuelType & fuel) == fuel);
        }

        if (!string.IsNullOrWhiteSpace(intent.VehicleType))
        {
            var body = ParseBody(intent.VehicleType);
            if (body != BodyType.None)
                q = q.Where(x => (x.BodyType & body) == body);
        }

        if (intent.MinYear.HasValue)
            q = q.Where(x => x.ModelYear >= intent.MinYear.Value);
        if (intent.MaxYear.HasValue)
            q = q.Where(x => x.ModelYear <= intent.MaxYear.Value);
        if (intent.MaxKm.HasValue)
            q = q.Where(x => x.OdometerKm <= intent.MaxKm.Value);

        foreach (var term in SplitTerms(intent.SearchQuery ?? intent.CarNameHint))
        {
            var t = term;
            q = q.Where(c =>
                (c.Brand != null && c.Brand.Contains(t)) ||
                (c.CatalogBrand != null && c.CatalogBrand.Contains(t)) ||
                (c.Model != null && c.Model.Contains(t)) ||
                (c.CatalogModelName != null && c.CatalogModelName.Contains(t)) ||
                (c.Series != null && c.Series.Contains(t)) ||
                (c.EngineCode != null && c.EngineCode.Contains(t)));
        }

        return await q.OrderBy(x => x.ListedPrice ?? x.DailyPrice).Take(take).ToListAsync(ct);
    }

    public async Task<Car?> ResolveCarAsync(int? selectedCarId, string? nameHint, CancellationToken ct)
    {
        if (selectedCarId is > 0)
        {
            var selected = await _context.Cars.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == selectedCarId && x.IsApproved, ct);
            if (selected is not null) return selected;
        }

        if (string.IsNullOrWhiteSpace(nameHint)) return null;

        var terms = SplitTerms(nameHint).ToList();
        if (terms.Count == 0) return null;

        var q = _context.Cars.AsNoTracking().Where(x => x.IsApproved);
        foreach (var term in terms)
        {
            var t = term;
            q = q.Where(c =>
                (c.Brand != null && c.Brand.Contains(t)) ||
                (c.CatalogBrand != null && c.CatalogBrand.Contains(t)) ||
                (c.Model != null && c.Model.Contains(t)) ||
                (c.CatalogModelName != null && c.CatalogModelName.Contains(t)) ||
                (c.Series != null && c.Series.Contains(t)));
        }

        return await q.OrderByDescending(x => x.CreatedOn).FirstOrDefaultAsync(ct);
    }

    public async Task<List<Car>> LoadCandidatesForRecommendationAsync(string? city, decimal? maxPrice, CancellationToken ct)
    {
        var q = _context.Cars.AsNoTracking().Where(x => x.IsApproved);
        if (!string.IsNullOrWhiteSpace(city))
        {
            var c = city.Trim();
            q = q.Where(x => x.City != null && x.City.Contains(c));
        }
        if (maxPrice.HasValue)
            q = q.Where(x => (x.ListedPrice ?? x.DailyPrice) <= maxPrice.Value);
        return await q.OrderBy(x => x.ListedPrice ?? x.DailyPrice).Take(40).ToListAsync(ct);
    }

    public async Task<List<Car>> LoadUserFavoritesAsync(string userId, CancellationToken ct)
    {
        return await _context.Favorites.AsNoTracking()
            .Where(f => f.UserId == userId)
            .Join(_context.Cars.AsNoTracking().Where(c => c.IsApproved),
                f => f.CarId, c => c.Id, (_, c) => c)
            .Take(20)
            .ToListAsync(ct);
    }

    public static CarAssistantDto MapCar(Car car, int? reliabilityScore = null, decimal? predicted = null)
    {
        var title = BuildTitle(car);
        var img = car.ImageUrls.FirstOrDefault();
        return new CarAssistantDto
        {
            Id = car.Id,
            Title = title,
            Brand = car.CatalogBrand ?? car.Brand,
            Model = car.CatalogModelName ?? car.Model,
            Year = car.ModelYear,
            Price = car.ListedPrice ?? car.PredictedPriceMid ?? car.DailyPrice,
            Mileage = car.OdometerKm,
            FuelType = car.FuelType.ToString(),
            Transmission = car.Transmission.ToString(),
            City = car.City,
            ImageUrl = img is null ? null : (img.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? img : "/Images/Upload/" + img),
            DetailUrl = $"/CarBrowse/Details/{car.Id}",
            ReliabilityScore = reliabilityScore,
            PredictedPrice = predicted ?? car.PredictedPriceMid
        };
    }

    private static string BuildTitle(Car car)
        => ((car.CatalogBrand ?? car.Brand ?? "Araç") + " " + (car.CatalogModelName ?? car.Model ?? string.Empty)).Trim();

    private static IEnumerable<string> SplitTerms(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) yield break;
        var stop = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "bana", "bir", "icin", "için", "lutfen", "lütfen", "getir", "goster", "göster", "listele", "analiz", "fiyat", "guven", "güven"
        };
        foreach (var raw in text.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var t = raw.Trim();
            if (t.Length < 2 || stop.Contains(t.ToLowerInvariant())) continue;
            yield return t;
        }
    }

    private static FuelType ParseFuel(string fuel)
    {
        var t = fuel.ToLowerInvariant();
        if (t.Contains("dizel")) return FuelType.Dizel;
        if (t.Contains("hibrit")) return FuelType.Hibrit;
        if (t.Contains("elektr")) return FuelType.Elektrik;
        if (t.Contains("benzin") || t.Contains("lpg")) return FuelType.Benzin;
        return FuelType.None;
    }

    private static BodyType ParseBody(string vehicle)
    {
        var t = vehicle.ToLowerInvariant();
        if (t.Contains("suv")) return BodyType.Suv;
        if (t.Contains("sedan")) return BodyType.Sedan;
        if (t.Contains("hatch")) return BodyType.Hatchback;
        return BodyType.None;
    }
}
