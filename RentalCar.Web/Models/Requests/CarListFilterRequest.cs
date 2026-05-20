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

    public bool HasFilterCriteria() =>
        !string.IsNullOrWhiteSpace(SearchString) ||
        !string.IsNullOrWhiteSpace(Brand) ||
        !string.IsNullOrWhiteSpace(Model) ||
        !string.IsNullOrWhiteSpace(Renk) ||
        !string.IsNullOrWhiteSpace(City) ||
        YakitTuru.HasValue ||
        Vites.HasValue ||
        BodyType.HasValue ||
        Yil.HasValue ||
        MinYil.HasValue ||
        MaxYil.HasValue ||
        MinKm.HasValue ||
        MaxKm.HasValue ||
        MinFiyat.HasValue ||
        MaxFiyat.HasValue;

    public string ToCriteriaSummary() =>
        $"marka:{Brand ?? "-"}, model:{Model ?? "-"}, renk:{Renk ?? "-"}, sehir:{City ?? "-"}, yakit:{YakitTuru?.ToString() ?? "-"}, vites:{Vites?.ToString() ?? "-"}, kasa:{BodyType?.ToString() ?? "-"}, yil:{Yil?.ToString() ?? "-"}, minYil:{MinYil?.ToString() ?? "-"}, maxYil:{MaxYil?.ToString() ?? "-"}, minKm:{MinKm?.ToString() ?? "-"}, maxKm:{MaxKm?.ToString() ?? "-"}, minFiyat:{MinFiyat?.ToString() ?? "-"}, maxFiyat:{MaxFiyat?.ToString() ?? "-"}, arama:{SearchString ?? "-"}";
}
