using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface ICarWriteService
{
    Task CreateAsync(Car car, CancellationToken cancellationToken = default);
    Task UpdateAsync(Car car, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
