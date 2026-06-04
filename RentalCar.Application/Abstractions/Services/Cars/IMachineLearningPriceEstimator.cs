using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public sealed class MachineLearningPriceEstimate
{
    public decimal? Min { get; init; }
    public decimal? Mid { get; init; }
    public decimal? Max { get; init; }
    public bool IsAvailable { get; init; }
    public string? UnavailableReason { get; init; }
}

public interface IMachineLearningPriceEstimator
{
    bool IsConfigured { get; }
    Task<MachineLearningPriceEstimate> TryEstimateAsync(Car car, CancellationToken cancellationToken = default);
}
