using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.ViewModels;

public class CarListViewModel
{
    public List<Car> Cars { get; set; } = new();
    public List<Car> RecommendedCars { get; set; } = new();
    public IReadOnlyDictionary<int, ListingReliabilityResult>? ReliabilityScores { get; set; }
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Renk { get; set; }
    public string? City { get; set; }
    public string? YakitTuru { get; set; }
    public string? Vites { get; set; }
    public string? BodyType { get; set; }
    public int? Yil { get; set; }
    public int? MinYil { get; set; }
    public int? MaxYil { get; set; }
    public int? MinKm { get; set; }
    public int? MaxKm { get; set; }
    public decimal? MinFiyat { get; set; }
    public decimal? MaxFiyat { get; set; }
    public string? SearchString { get; set; }
    public string? PostedBy { get; set; }
}
