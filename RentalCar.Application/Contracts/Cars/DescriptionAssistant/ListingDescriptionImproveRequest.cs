namespace RentalCar.Application.Contracts.Cars.DescriptionAssistant;

public sealed class ListingDescriptionImproveRequest
{
    public int? CarId { get; set; }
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

public enum DescriptionTone
{
    Professional = 0,
    Friendly = 1,
    DealerStyle = 2,
    Short = 3,
    Detailed = 4
}
