using RentalCar.Application.Contracts.Cars;
using RentalCar.Web.Models.Requests;

namespace RentalCar.Web.Mappers;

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
            TrimPackage = request.TrimPackage,
            ModelYear = request.ModelYear,
            OdometerKm = request.OdometerKm,
            ListedPrice = request.ListedPrice,
            Transmission = request.Transmission,
            TransmissionCode = request.TransmissionCode,
            FuelType = request.FuelType,
            EngineDisplacementLiters = request.EngineDisplacementLiters,
            EnginePowerHp = request.EnginePowerHp,
            TorqueNm = request.TorqueNm,
            EngineCode = request.EngineCode,
            Drivetrain = request.Drivetrain,
            FuelTankLiters = request.FuelTankLiters,
            FuelConsumptionLPer100Km = request.FuelConsumptionLPer100Km,
            ListingBodyType = request.ListingBodyType,
            BodyStyleLabel = request.BodyStyleLabel,
            TrimLevelLabel = request.TrimLevelLabel,
            Color = request.Color,
            City = request.City,
            Plate = request.Plate,
            Vin = request.Vin,
            VehicleCondition = request.VehicleCondition,
            HasAccidentRecord = request.HasAccidentRecord,
            BodyWorkNotes = request.BodyWorkNotes,
            HasServiceHistory = request.HasServiceHistory,
            PreviousOwnerCount = request.PreviousOwnerCount,
            TaxAmount = request.TaxAmount,
            TradeInAccepted = request.TradeInAccepted,
            SellerType = request.SellerType,
            ImageUrls = imageUrls,
            ListingDescription = request.ListingDescription
        };
    }
}
