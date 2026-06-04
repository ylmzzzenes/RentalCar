using RentalCar.Application.AI.Models;
using RentalCar.Application.Contracts.AI.Assistant;

namespace RentalCar.Application.AI.Responses
{
    public class AiCompletionResult
    {
        public string Message { get; set; } = string.Empty;
        public string Intent { get; set; } = "fallback";
        public List<ChatCarCard> Cars { get; set; } = new();
        public ChatFilterSuggestion? SuggestedFilters { get; set; }
        public PriceAnalysisDto? PriceAnalysis { get; set; }
        public ReliabilityAnalysisDto? ReliabilityAnalysis { get; set; }
        public List<string> FollowUpQuestions { get; set; } = new();
        public ListingCompletenessDto? ListingCompleteness { get; set; }
        public SellerQuestionsDto? SellerQuestions { get; set; }
        public ImprovedDescriptionDto? ImprovedDescription { get; set; }
        public ComparisonResultDto? ComparisonResult { get; set; }
    }
}
