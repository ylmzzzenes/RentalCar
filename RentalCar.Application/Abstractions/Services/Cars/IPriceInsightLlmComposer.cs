using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public sealed class PriceInsightLlmLayer
{
    public string Explanation { get; init; } = string.Empty;
    public string PurchaseAdvice { get; init; } = string.Empty;
    public IReadOnlyList<string> PositiveFactors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> NegativeFactors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Risks { get; init; } = Array.Empty<string>();
    public bool UsedLlm { get; init; }
}

public interface IPriceInsightLlmComposer
{
    bool IsConfigured { get; }
    Task<PriceInsightLlmLayer?> TryComposeAsync(
        Car car,
        CarPriceInsightResult ruleAnalysis,
        CancellationToken cancellationToken = default);
}
