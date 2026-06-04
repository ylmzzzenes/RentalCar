namespace RentalCar.Application.Contracts.AI.Assistant;

public sealed class PriceAnalysisDto
{
    public int CarId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal? ListedPrice { get; set; }
    public decimal? ReferencePrice { get; set; }
    public string? ReferenceSource { get; set; }
    public decimal? PredictedPrice { get; set; }
    public decimal? MarketMedianPrice { get; set; }
    public int SimilarListingCount { get; set; }
    public decimal? DifferenceAmount { get; set; }
    public decimal? DifferencePercent { get; set; }
    public string Label { get; set; } = string.Empty;
    public string LabelSeverity { get; set; } = "neutral";
    public decimal? NegotiationMinPrice { get; set; }
    public decimal? NegotiationMaxPrice { get; set; }
    public string? ConfidenceLevel { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public string? MlPerspectiveLabel { get; set; }
    public decimal? MlPerspectiveReference { get; set; }
    public string? MarketPerspectiveLabel { get; set; }
    public decimal? MarketPerspectiveReference { get; set; }
    public string? LlmFormattedReport { get; set; }
    public string? LlmExplanation { get; set; }
    public string? LlmPurchaseAdvice { get; set; }
    public bool LlmUsed { get; set; }
    public List<string> RiskFactors { get; set; } = new();
}
