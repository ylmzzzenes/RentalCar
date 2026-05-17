using RentalCar.Application.Contracts.Cars;
using RentalCar.Infrastructure.Services.Cars;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RentalCar.Web.Services.Cars
{
    public class CarListPageService : ICarListPageService
    {
        private readonly CarServices _carsServices;

        public CarListPageService(CarServices carsServices)
        {
            _carsServices = carsServices;
        }

        public async Task<CarListPageResult> BuildAsync(
            bool isAdmin,
            CancellationToken cancellationToken = default)
        {
            var cars = await _carsServices.GetAllAsync(cancellationToken);

            if (!isAdmin)
                cars = cars.Where(x => x.IsApproved).ToList();

            return new CarListPageResult
            {
                Cars = cars
            };
        }

    }
}
