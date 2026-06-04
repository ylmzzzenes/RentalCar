namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

/// <summary>LLM katmanı — ML ve kural tabanlı sayısal analizden bağımsız niteliksel değerlendirme.</summary>
public sealed record LlmPriceAnalysisSection
{
    public bool UsedLlm { get; init; }
    /// <summary>LLM Kısa Karar etiketi (sistem etiketinden bağımsız).</summary>
    public string? ShortDecision { get; init; }
    /// <summary>Markdown formatında tam uzman raporu (LLM açıklama motoru).</summary>
    public string FormattedReport { get; init; } = string.Empty;
    public string? ConfidenceLevelTr { get; init; }
    public string Explanation { get; init; } = string.Empty;
    public string PurchaseAdvice { get; init; } = string.Empty;
    public string? Detail { get; init; }
    public IReadOnlyList<string> PositiveFactors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> RiskFactors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> SellerQuestions { get; init; } = Array.Empty<string>();
}
