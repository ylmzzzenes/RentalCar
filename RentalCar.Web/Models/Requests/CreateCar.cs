using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using RentalCar.Domain.Enums;
using VehicleDriveType = RentalCar.Domain.Enums.DriveType;

namespace RentalCar.Web.Models.Requests;

public class CreateCar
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
    public VehicleDriveType Drivetrain { get; set; }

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

    public List<IFormFile>? PhotoUploads { get; set; }

    [Required(ErrorMessage = "İlan açıklaması zorunludur.")]
    [MinLength(30, ErrorMessage = "İlan açıklaması en az 30 karakter olmalıdır.")]
    [MaxLength(8000, ErrorMessage = "İlan açıklaması en fazla 8000 karakter olabilir.")]
    [Display(Name = "İlan açıklaması")]
    public string? ListingDescription { get; set; }
}
