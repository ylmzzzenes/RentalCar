namespace RentalCar.Application.Contracts.Cars.SellerQuestions;

public sealed class SellerQuestionDto
{
    public string Question { get; init; } = string.Empty;
    public string Category { get; init; } = "Genel";
    public string Reason { get; init; } = string.Empty;
    public string Priority { get; init; } = "Medium";
}
