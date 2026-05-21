using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface ICarPriceInsightService
{
    Task<CarPriceInsightResult> AnalyzeAsync(
        Car car,
        IReadOnlyList<Car> comparableCars,
        AnalysisEngineType engine = AnalysisEngineType.Hybrid,
        CancellationToken cancellationToken = default);
}
