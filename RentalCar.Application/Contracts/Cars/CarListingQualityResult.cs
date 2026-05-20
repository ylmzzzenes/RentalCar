namespace RentalCar.Application.Contracts.Cars;

public sealed class CarListingQualityResult
{
    public int OverallScore { get; init; }
    public int TitleScore { get; init; }
    public int DescriptionScore { get; init; }
    public int PriceScore { get; init; }
    public int ImageScore { get; init; }
    public int DetailRichnessScore { get; init; }
    public string QualityLabel { get; init; } = "Medium";
    public string QualityLabelTr { get; init; } = "Orta";
    public IReadOnlyList<string> Suggestions { get; init; } = Array.Empty<string>();
}
