using RentalCar.ViewModels;
using RentalCar.Web.Models.Requests;

namespace RentalCar.Web.Services.Cars;

public interface ICarListPageService
{
    Task<CarListViewModel> BuildAsync(
        CarListFilterRequest filter,
        bool isAdmin,
        CancellationToken cancellationToken = default);
}
