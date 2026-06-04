using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;

namespace RentalCar.ImportTool.Benchmark;

internal static class DummyCarFactory
{
    private static readonly Random Rng = new(42);

    public static Car Create(int sequence)
    {
        var brand = BenchmarkConstants.Brands[sequence % BenchmarkConstants.Brands.Length];
        var model = BenchmarkConstants.Models[sequence % BenchmarkConstants.Models.Length];
        var year = 2015 + (sequence % 10);
        var km = 10_000 + (sequence % 190) * 1_000;
        var price = 450_000m + (sequence % 120) * 25_000m;
        var city = BenchmarkConstants.Cities[sequence % BenchmarkConstants.Cities.Length];

        return new Car
        {
            Vin = $"{BenchmarkConstants.VinPrefix}{sequence:D8}",
            Brand = brand,
            CatalogBrand = brand,
            Model = model,
            CatalogModelName = model,
            ModelYear = year,
            OdometerKm = km,
            ListedPrice = price,
            City = city,
            Color = sequence % 2 == 0 ? "Beyaz" : "Gri",
            FuelType = sequence % 3 == 0 ? FuelType.Dizel : FuelType.Benzin,
            Transmission = sequence % 2 == 0 ? Gear.Otomatik : Gear.Manuel,
            BodyType = BodyType.Sedan,
            Drivetrain = RentalCar.Domain.Enums.DriveType.FWD,
            VehicleCondition = VehicleCondition.IkinciEl,
            SellerType = ListingSellerType.Galeri,
            ShortDescription = $"Benchmark ilan #{sequence}. {brand} {model}, {year} model, {km:N0} km.",
            FullDescription = $"Bu kayit performans testi icin uretilmistir. {brand} {model} {year} {km} km {city}.",
            ImageUrls = new List<string> { $"bench/{sequence % 20}.jpg" },
            IsApproved = sequence % 10 != 0,
            Security = Security.None,
            InternalEquipment = InternalEquipment.None,
            ExternalEquipment = ExternalEquipment.None,
            DailyPrice = Math.Round(price / 30m, 2),
            WeeklyPrice = Math.Round(price / 4m, 2),
            MonthlyPrice = price,
            PredictedPriceMid = Math.Round(price * 0.95m, 0),
            PredictedPriceMin = Math.Round(price * 0.88m, 0),
            PredictedPriceMax = Math.Round(price * 1.05m, 0),
            CreatedOn = DateTime.UtcNow.AddMinutes(-sequence),
            ModifiedOn = DateTime.UtcNow
        };
    }

    public static CarListFilterCriteria DefaultFilterCriteria() => new()
    {
        Brand = "Volkswagen",
        Model = "Passat",
        MinYear = 2018,
        MaxYear = 2023,
        MinKm = 20_000,
        MaxKm = 150_000,
        City = "Istanbul"
    };
}

internal sealed class CarListFilterCriteria
{
    public string Brand { get; init; } = "";
    public string Model { get; init; } = "";
    public int MinYear { get; init; }
    public int MaxYear { get; init; }
    public int MinKm { get; init; }
    public int MaxKm { get; init; }
    public string City { get; init; } = "";
}
