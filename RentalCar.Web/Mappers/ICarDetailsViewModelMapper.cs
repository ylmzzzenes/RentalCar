using RentalCar.Application.Contracts.Cars;
using RentalCar.ViewModels;

namespace RentalCar.Web.Mappers;

public interface ICarDetailsViewModelMapper
{
    CarDetailsViewModel Map(CarDetailsPageResult result);
}
