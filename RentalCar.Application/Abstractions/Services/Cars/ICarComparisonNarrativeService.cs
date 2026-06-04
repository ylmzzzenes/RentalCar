using RentalCar.Application.Contracts.Cars.Comparison;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface ICarComparisonNarrativeService
{
    Task<string?> GenerateNarrativeAsync(CarComparisonResult comparison, CancellationToken cancellationToken = default);
}
