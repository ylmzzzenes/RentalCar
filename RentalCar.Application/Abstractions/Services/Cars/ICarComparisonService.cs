using RentalCar.Application.Contracts.Cars.Comparison;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface ICarComparisonService
{
    Task<CarComparisonResult> CompareAsync(IReadOnlyList<int> carIds, CancellationToken cancellationToken = default);
}
