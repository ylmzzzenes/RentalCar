namespace RentalCar.Application.Contracts.Cars;

public sealed class PriceAnalysisOptions
{
    public string DefaultEngine { get; set; } = nameof(AnalysisEngineType.Hybrid);
    public bool MachineLearningEnabled { get; set; }

    /// <summary>Eski eğitim verisine göre ML tahminlerine eklenecek TL düzeltmesi.</summary>
    public decimal StaleDataAdjustmentTl { get; set; } = 100_000m;

    /// <summary>Alt/üst bandı için orta tahmine uygulanan oran (ör. 0.08 = ±%8).</summary>
    public decimal MlBandSpreadPercent { get; set; } = 0.08m;

    /// <summary>UI'da gösterilen Tahmin satırı = model orta × (1 + bu oran).</summary>
    public decimal MlDisplayUpliftPercent { get; set; } = 0.10m;
}
