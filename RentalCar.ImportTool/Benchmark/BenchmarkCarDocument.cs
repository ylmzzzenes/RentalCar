using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using RentalCar.Domain.Entities;

namespace RentalCar.ImportTool.Benchmark;

[BsonIgnoreExtraElements]
internal sealed class BenchmarkCarDocument
{
    [BsonId]
    public int Id { get; set; }

    public string Vin { get; set; } = "";
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public int? ModelYear { get; set; }
    public int? OdometerKm { get; set; }
    public decimal? ListedPrice { get; set; }
    public string? City { get; set; }
    public string? Color { get; set; }
    public string FuelType { get; set; } = "";
    public string Transmission { get; set; } = "";
    public bool IsApproved { get; set; }
    public DateTime CreatedOn { get; set; }
    public string? ShortDescription { get; set; }
    public string? FullDescription { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public List<BenchmarkCommentEmbed> Comments { get; set; } = new();
    public List<BenchmarkRatingEmbed> Ratings { get; set; } = new();

    public static BenchmarkCarDocument FromCar(Car car, int sqlId) => new()
    {
        Id = sqlId,
        Vin = car.Vin ?? "",
        Brand = car.Brand,
        Model = car.Model,
        ModelYear = car.ModelYear,
        OdometerKm = car.OdometerKm,
        ListedPrice = car.ListedPrice,
        City = car.City,
        Color = car.Color,
        FuelType = car.FuelType.ToString(),
        Transmission = car.Transmission.ToString(),
        IsApproved = car.IsApproved,
        CreatedOn = car.CreatedOn,
        ShortDescription = car.ShortDescription,
        FullDescription = car.FullDescription,
        ImageUrls = car.ImageUrls?.ToList() ?? new List<string>()
    };
}

internal sealed class BenchmarkCommentEmbed
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime CreatedOn { get; set; }
}

internal sealed class BenchmarkRatingEmbed
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int Score { get; set; }
}
