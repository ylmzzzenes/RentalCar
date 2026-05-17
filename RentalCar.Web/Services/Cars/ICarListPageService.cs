using RentalCar.Application.Contracts.Cars;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RentalCar.Web.Services.Cars
{
    public interface ICarListPageService
    {
        Task<CarListPageResult> BuildAsync(
            bool isAdmin,
            CancellationToken cancellationToken = default);
    }
}
