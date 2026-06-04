namespace RentalCar.Application.Contracts.Cars.ListingCompleteness;

public sealed class CompleteListingUpdate
{
    public int CarId { get; set; }
    public string? City { get; set; }
    public int? HasAccidentRecord { get; set; }
    public int? TaxAmount { get; set; }
    public string? BodyWorkNotes { get; set; }
    public int? HasServiceHistory { get; set; }
    public string? FullDescription { get; set; }
    public string? TrimPackage { get; set; }
    public string? Color { get; set; }
    public string? SellerType { get; set; }
    public bool? TradeInAccepted { get; set; }
    public bool AppendExpertiseNote { get; set; }
    public bool AppendInspectionNote { get; set; }
    public bool AppendTireNote { get; set; }
    public bool AppendWarrantyNote { get; set; }
}
