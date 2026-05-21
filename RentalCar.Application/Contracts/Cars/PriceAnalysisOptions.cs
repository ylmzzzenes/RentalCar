namespace RentalCar.Application.Contracts.Cars;

public sealed class PriceAnalysisOptions
{
    public string DefaultEngine { get; set; } = nameof(AnalysisEngineType.Hybrid);
    public bool MachineLearningEnabled { get; set; }
}
