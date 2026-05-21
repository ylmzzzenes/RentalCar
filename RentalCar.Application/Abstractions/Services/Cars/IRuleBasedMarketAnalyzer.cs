using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface IRuleBasedMarketAnalyzer
{
    CarPriceInsightResult Analyze(Car car, IReadOnlyList<Car> comparableCars);
}
