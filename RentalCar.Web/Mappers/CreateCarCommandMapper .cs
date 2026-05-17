using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Web.Models.Requests;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RentalCar.Web.Mappers
{
    public class CreateCarCommandMapper : ICreateCarCommandMapper
    {
        public CreateCarCommand Map(
            CreateCar request,
            string ownerUserId,
            List<string> imageUrls)
        {
            return new CreateCarCommand
            {
                CatalogBrand = request.CatalogBrand,
                Series = request.Series,
                Model = request.Model,
                ModelYear = request.ModelYear,
                OdometerKm = request.OdometerKm,
                ListedPrice = request.ListedPrice,
                Transmission = request.Transmission,
                FuelType = request.FuelType,
                EngineDisplacementLiters = request.EngineDisplacementLiters,
                EnginePowerHp = request.EnginePowerHp,
                Drivetrain = request.Drivetrain,
                FuelTankLiters = request.FuelTankLiters,
                ListingBodyType = request.ListingBodyType,
                Color = request.Color,
                VehicleCondition = request.VehicleCondition,
                BodyWorkNotes = request.BodyWorkNotes,
                TradeInAccepted = request.TradeInAccepted,
                SellerType = request.SellerType,
                ImageUrls = imageUrls
            };
        }
        }
}
