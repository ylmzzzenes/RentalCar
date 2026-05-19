using RentalCar.Domain.Entities;
using RentalCar.Web.Models.Requests;

namespace RentalCar.Web.Services.Cars;

public class CarListFilterService : ICarListFilterService
{
    public Task<List<Car>> ApplyAsync(
        IEnumerable<Car> cars,
        CarListFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var query = cars.AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.PostedBy))
            query = query.Where(c => c.PostedByUserId == filter.PostedBy);

        if (!string.IsNullOrWhiteSpace(filter.SearchString))
        {
            var s = filter.SearchString.Trim();

            query = query.Where(c =>
                (c.Brand != null && c.Brand.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                (c.Model != null && c.Model.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                (c.Color != null && c.Color.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                (c.CatalogBrand != null && c.CatalogBrand.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                (c.CatalogModelName != null && c.CatalogModelName.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                (c.TrimPackage != null && c.TrimPackage.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                (c.EngineCode != null && c.EngineCode.Contains(s, StringComparison.OrdinalIgnoreCase))
            );
        }

        if (!string.IsNullOrWhiteSpace(filter.Brand))
            query = query.Where(c => c.Brand != null && c.Brand.Contains(filter.Brand, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Model))
            query = query.Where(c => c.Model != null && c.Model.Contains(filter.Model, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Renk))
            query = query.Where(c => c.Color != null && c.Color.Contains(filter.Renk, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.City))
            query = query.Where(c => c.City != null && c.City.Contains(filter.City, StringComparison.OrdinalIgnoreCase));

        if (filter.YakitTuru != null)
            query = query.Where(c => c.FuelType == filter.YakitTuru);

        if (filter.Vites != null)
            query = query.Where(c => c.Transmission == filter.Vites);

        if (filter.BodyType != null)
            query = query.Where(c => c.BodyType == filter.BodyType);

        if (filter.Yil != null)
            query = query.Where(c => c.ModelYear == filter.Yil);

        if (filter.MinYil.HasValue)
            query = query.Where(c => c.ModelYear.HasValue && c.ModelYear.Value >= filter.MinYil.Value);

        if (filter.MaxYil.HasValue)
            query = query.Where(c => c.ModelYear.HasValue && c.ModelYear.Value <= filter.MaxYil.Value);

        if (filter.MinKm.HasValue)
            query = query.Where(c => c.OdometerKm.HasValue && c.OdometerKm.Value >= filter.MinKm.Value);

        if (filter.MaxKm.HasValue)
            query = query.Where(c => c.OdometerKm.HasValue && c.OdometerKm.Value <= filter.MaxKm.Value);

        if (filter.MinFiyat.HasValue)
            query = query.Where(c => c.ListedPrice.HasValue && c.ListedPrice.Value >= filter.MinFiyat.Value);

        if (filter.MaxFiyat.HasValue)
            query = query.Where(c => c.ListedPrice.HasValue && c.ListedPrice.Value <= filter.MaxFiyat.Value);

        var list = query
            .OrderByDescending(c => c.CreatedOn)
            .ToList();

        return Task.FromResult(list);
    }
}
