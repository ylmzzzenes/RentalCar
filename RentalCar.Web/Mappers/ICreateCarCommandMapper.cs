using RentalCar.Application.Contracts.Cars;
using RentalCar.Web.Models.Requests;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RentalCar.Web.Mappers
{
    public interface ICreateCarCommandMapper
    {
        CreateCarCommand Map(CreateCar request, string ownerUserId, List<string> imageUrls);
    }
}
