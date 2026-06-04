using RentalCar.Application.Contracts.Cars.DescriptionAssistant;

namespace RentalCar.Web.Models.Requests;

public sealed class ImproveDescriptionApiRequest
{
    public string OriginalDescription { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Model { get; set; }
    public int? Year { get; set; }
    public int? Mileage { get; set; }
    public string? FuelType { get; set; }
    public string? Transmission { get; set; }
    public string? DamageInfo { get; set; }
    public string? PaintChangedInfo { get; set; }
    public string? ServiceHistory { get; set; }
    public string? City { get; set; }
    public DescriptionTone Tone { get; set; } = DescriptionTone.Professional;
}
