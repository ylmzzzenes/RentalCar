namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class AiAssistantResponse
{
    public string Message { get; set; } = string.Empty;
    public string Intent { get; set; } = nameof(AiAssistantIntent.GeneralHelp);
    public bool Success { get; set; } = true;
    public List<CarAssistantDto> Cars { get; set; } = new();
    public PriceAnalysisDto? PriceAnalysis { get; set; }
    public ReliabilityAnalysisDto? ReliabilityAnalysis { get; set; }
    public List<string> Suggestions { get; set; } = new();
    public List<string> FollowUpQuestions { get; set; } = new();
    public ListingCompletenessDto? ListingCompleteness { get; set; }
    public SellerQuestionsDto? SellerQuestions { get; set; }
    public ImprovedDescriptionDto? ImprovedDescription { get; set; }
    public ComparisonResultDto? ComparisonResult { get; set; }
}
