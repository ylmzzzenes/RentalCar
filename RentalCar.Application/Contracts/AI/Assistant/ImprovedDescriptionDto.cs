namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class ImprovedDescriptionDto
{
    public string OriginalDescription { get; set; } = string.Empty;
    public string ImprovedDescription { get; set; } = string.Empty;
    public List<string> DetectedIssues { get; set; } = new();
    public string? Warning { get; set; }
}
