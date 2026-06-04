namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

public sealed record MarketReferenceResult
{
    public int SimilarListingCount { get; init; }
    public decimal? ReferencePrice { get; init; }
    public string ReferenceSource { get; init; } = ReferencePriceSources.InsufficientData;
    public decimal? MedianPrice { get; init; }
    public decimal? AveragePrice { get; init; }
    public decimal? TrimmedMeanPrice { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public decimal? Q1Price { get; init; }
    public decimal? Q3Price { get; init; }
    public string UsedCriteria { get; init; } = string.Empty;
    public string? RelaxedCriteria { get; init; }
    public PriceConfidenceLevel ConfidenceLevel { get; init; } = PriceConfidenceLevel.Low;
    public bool IsMarketReferenceWeak { get; init; } = true;
}
