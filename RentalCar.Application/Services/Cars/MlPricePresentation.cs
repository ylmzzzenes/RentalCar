using Microsoft.Extensions.Options;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;

namespace RentalCar.Application.Services.Cars;

/// <summary>ML tahminlerini eski eğitim verisine göre ayarlar ve görünür alt/orta/üst bandı üretir.</summary>
public static class MlPricePresentation
{
    public static (decimal Mid, decimal Low, decimal High) Apply(
        decimal? mid,
        decimal? low,
        decimal? high,
        PriceAnalysisOptions? options = null,
        bool applyStaleDataAdjustment = true)
    {
        if (mid is not > 0)
            return (0, 0, 0);

        var adjustment = applyStaleDataAdjustment
            ? (options?.StaleDataAdjustmentTl ?? 100_000m)
            : 0m;
        var spread = options?.MlBandSpreadPercent ?? 0.08m;
        if (spread <= 0 || spread >= 0.5m)
            spread = 0.08m;

        var adjustedMid = Math.Round(mid.Value + adjustment, 0);
        var adjustedLow = low is > 0 ? Math.Round(low.Value + adjustment, 0) : 0;
        var adjustedHigh = high is > 0 ? Math.Round(high.Value + adjustment, 0) : 0;

        if (adjustedLow <= 0 || adjustedHigh <= 0 || adjustedLow >= adjustedHigh || adjustedLow == adjustedHigh)
        {
            adjustedLow = Math.Round(adjustedMid * (1m - spread), 0);
            adjustedHigh = Math.Round(adjustedMid * (1m + spread), 0);
        }

        if (adjustedLow >= adjustedMid)
            adjustedLow = Math.Max(1, Math.Round(adjustedMid * (1m - spread), 0));
        if (adjustedHigh <= adjustedMid)
            adjustedHigh = Math.Round(adjustedMid * (1m + spread), 0);

        return (adjustedMid, adjustedLow, adjustedHigh);
    }

    /// <summary>UI fiyat bandı: Tahmin = orta + uplift%, Alt/Üst model bandından (birbirinden farklı).</summary>
    public static (decimal DisplayTahmin, decimal DisplayAlt, decimal DisplayUst, decimal ModelMid) ToDisplayBand(
        decimal? mid,
        decimal? low,
        decimal? high,
        PriceAnalysisOptions? options = null,
        bool applyStaleDataAdjustment = true)
    {
        var (modelMid, modelLow, modelHigh) = Apply(mid, low, high, options, applyStaleDataAdjustment);
        if (modelMid <= 0)
            return (0, 0, 0, 0);

        var uplift = options?.MlDisplayUpliftPercent ?? 0.10m;
        if (uplift < 0 || uplift > 0.5m)
            uplift = 0.10m;

        var displayTahmin = Math.Round(modelMid * (1m + uplift), 0);
        var displayAlt = modelLow > 0 && modelLow < modelHigh ? modelLow : Math.Round(modelMid * (1m - (options?.MlBandSpreadPercent ?? 0.08m)), 0);
        var displayUst = modelHigh > modelLow ? modelHigh : Math.Round(modelMid * (1m + (options?.MlBandSpreadPercent ?? 0.08m)), 0);
        if (displayAlt >= displayTahmin)
            displayAlt = Math.Max(1, Math.Round(modelMid * 0.92m, 0));
        if (displayUst <= displayTahmin)
            displayUst = Math.Round(modelMid * 1.08m, 0);

        return (displayTahmin, displayAlt, displayUst, modelMid);
    }

    public static MachineLearningPriceEstimate ApplyToEstimate(
        MachineLearningPriceEstimate estimate,
        IOptions<PriceAnalysisOptions>? options = null,
        bool applyStaleDataAdjustment = true)
    {
        if (!estimate.IsAvailable || estimate.Mid is not > 0)
            return estimate;

        var (mid, low, high) = Apply(estimate.Mid, estimate.Min, estimate.Max, options?.Value, applyStaleDataAdjustment);
        return new MachineLearningPriceEstimate
        {
            IsAvailable = true,
            Mid = mid,
            Min = low,
            Max = high,
            UnavailableReason = estimate.UnavailableReason
        };
    }
}
