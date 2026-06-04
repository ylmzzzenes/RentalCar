using RentalCar.Domain.Enums;
using DriveType = RentalCar.Domain.Enums.DriveType;

namespace RentalCar.Application.Contracts.Cars;

public class CreateCarCommand
{
    public string? CatalogBrand { get; set; }
    public string? Series { get; set; }
    public string? Model { get; set; }
    public string? TrimPackage { get; set; }
    public int? ModelYear { get; set; }
    public int? OdometerKm { get; set; }
    public decimal? ListedPrice { get; set; }

    public Gear Transmission { get; set; }
    public string? TransmissionCode { get; set; }
    public FuelType FuelType { get; set; }
    public double? EngineDisplacementLiters { get; set; }
    public int? EnginePowerHp { get; set; }
    public int? TorqueNm { get; set; }
    public string? EngineCode { get; set; }
    public DriveType Drivetrain { get; set; }

    public int? FuelTankLiters { get; set; }
    public double? FuelConsumptionLPer100Km { get; set; }
    public BodyType ListingBodyType { get; set; }
    public string? BodyStyleLabel { get; set; }
    public string? TrimLevelLabel { get; set; }

    public string? Color { get; set; }
    public string? City { get; set; }
    public string? Plate { get; set; }
    public string? Vin { get; set; }
    public VehicleCondition VehicleCondition { get; set; }
    public int? HasAccidentRecord { get; set; }
    public string? BodyWorkNotes { get; set; }
    public int? HasServiceHistory { get; set; }
    public int? PreviousOwnerCount { get; set; }
    public int? TaxAmount { get; set; }
    public bool TradeInAccepted { get; set; }
    public ListingSellerType SellerType { get; set; }

    public List<string> ImageUrls { get; set; } = new();
    public string? ListingDescription { get; set; }
}
