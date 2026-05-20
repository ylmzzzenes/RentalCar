using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface ICarListingQualityService
{
    Task<CarListingQualityResult> AnalyzeAsync(Car car, CancellationToken cancellationToken = default);
}
