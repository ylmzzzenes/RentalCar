namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

public sealed record PriceAnalysisResult
{
    public int CarId { get; init; }
    public string CarTitle { get; init; } = string.Empty;

    public decimal? ListedPrice { get; init; }
    public decimal? ReferencePrice { get; init; }
    public string ReferenceSource { get; init; } = ReferencePriceSources.InsufficientData;

    public decimal? PredictedPrice { get; init; }
    public decimal? PredictedPriceLow { get; init; }
    public decimal? PredictedPriceHigh { get; init; }
    public bool UsedMachineLearning { get; init; }

    public decimal? MarketMedianPrice { get; init; }
    public decimal? MarketAveragePrice { get; init; }
    public decimal? MarketMinPrice { get; init; }
    public decimal? MarketMaxPrice { get; init; }
    public int SimilarListingCount { get; init; }
    public string MarketCriteria { get; init; } = string.Empty;
    public string? MarketRelaxedCriteria { get; init; }

    public decimal? DifferenceAmount { get; init; }
    public decimal? DifferencePercent { get; init; }

    public string PriceLabel { get; init; } = "Belirsiz";
    public string PriceLabelSeverity { get; init; } = "neutral";
    public string PriceLabelExplanation { get; init; } = string.Empty;

    public decimal? NegotiationMinPrice { get; init; }
    public decimal? NegotiationMaxPrice { get; init; }
    public string NegotiationGuidance { get; init; } = string.Empty;

    public PriceConfidenceLevel ConfidenceLevel { get; init; } = PriceConfidenceLevel.Low;
    public string ConfidenceExplanation { get; init; } = string.Empty;

    public IReadOnlyList<string> PositiveFactors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> RiskFactors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> SellerQuestions { get; init; } = Array.Empty<string>();

    /// <summary>Kural + birleşik referans özeti (LLM ile değiştirilmez).</summary>
    public string Summary { get; init; } = string.Empty;
    public string Recommendation { get; init; } = string.Empty;

    public PricePerspectiveSnapshot? MlPerspective { get; init; }
    public PricePerspectiveSnapshot? MarketPerspective { get; init; }
    public LlmPriceAnalysisSection? LlmAnalysis { get; init; }

    [Obsolete("Use LlmAnalysis.Explanation")]
    public string? NarrativeExplanation => LlmAnalysis?.Detail ?? LlmAnalysis?.Explanation;

    [Obsolete("Use LlmAnalysis.UsedLlm")]
    public bool UsedLlmNarrative => LlmAnalysis?.UsedLlm ?? false;
}
