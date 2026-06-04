namespace RentalCar.Application.Contracts.Cars.PriceAnalysis;

public sealed class PriceAnalysisPromptContext
{
    public PriceAnalysisResult Result { get; init; } = new();
}
