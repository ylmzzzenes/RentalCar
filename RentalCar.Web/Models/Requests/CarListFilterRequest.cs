using RentalCar.Domain.Enums;

namespace RentalCar.Web.Models.Requests;

public class CarListFilterRequest
{
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public string? Renk { get; set; }
    public string? City { get; set; }
    public FuelType? YakitTuru { get; set; }
    public Gear? Vites { get; set; }
    public BodyType? BodyType { get; set; }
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
