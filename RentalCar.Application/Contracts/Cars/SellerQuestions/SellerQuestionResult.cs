namespace RentalCar.Application.Contracts.Cars.SellerQuestions;

public sealed class SellerQuestionResult
{
    public int CarId { get; init; }
    public IReadOnlyList<SellerQuestionDto> Questions { get; init; } = Array.Empty<SellerQuestionDto>();
    public string Summary { get; init; } = string.Empty;
    public string CopyText { get; init; } = string.Empty;
}
