namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class SellerQuestionsDto
{
    public int CarId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string CopyText { get; set; } = string.Empty;
    public List<SellerQuestionItemDto> Questions { get; set; } = new();
}

public sealed class SellerQuestionItemDto
{
    public string Question { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
}
