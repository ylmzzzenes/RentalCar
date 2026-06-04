using FluentValidation;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Enums;
using VehicleDriveType = RentalCar.Domain.Enums.DriveType;

namespace RentalCar.Application.Validators.Cars;

public sealed class CreateCarCommandValidator : AbstractValidator<CreateCarCommand>
{
    public CreateCarCommandValidator()
    {
        RuleFor(x => x.CatalogBrand)
            .NotEmpty().WithMessage("Marka zorunludur.")
            .MaximumLength(120).WithMessage("Marka en fazla 120 karakter olabilir.");

        RuleFor(x => x.Model)
            .NotEmpty().WithMessage("Model zorunludur.")
            .MaximumLength(200).WithMessage("Model en fazla 200 karakter olabilir.");

        RuleFor(x => x.ListingDescription)
            .NotEmpty().WithMessage("İlan açıklaması zorunludur.")
            .MinimumLength(30).WithMessage("İlan açıklaması en az 30 karakter olmalıdır.")
            .MaximumLength(8000).WithMessage("İlan açıklaması en fazla 8000 karakter olabilir.");

        RuleFor(x => x.ListedPrice)
            .GreaterThan(0).WithMessage("Fiyat 0'dan büyük olmalıdır.");

        RuleFor(x => x.ModelYear)
            .InclusiveBetween(1950, DateTime.UtcNow.Year + 1)
            .When(x => x.ModelYear.HasValue)
            .WithMessage($"Yıl 1950–{DateTime.UtcNow.Year + 1} arasında olmalıdır.");

        RuleFor(x => x.OdometerKm)
            .InclusiveBetween(0, 2_000_000)
            .When(x => x.OdometerKm.HasValue)
            .WithMessage("Kilometre geçerli aralıkta olmalıdır.");

        RuleFor(x => x.FuelType)
            .NotEqual(FuelType.None).WithMessage("Yakıt tipi seçiniz.");

        RuleFor(x => x.Transmission)
            .NotEqual(Gear.None).WithMessage("Vites tipi seçiniz.");

        RuleFor(x => x.Drivetrain)
            .NotEqual(VehicleDriveType.None).WithMessage("Çekiş tipi seçiniz.");

        RuleFor(x => x.ListingBodyType)
            .NotEqual(BodyType.None).WithMessage("Kasa tipi seçiniz.");

        RuleFor(x => x.TorqueNm)
            .InclusiveBetween(0, 5_000)
            .When(x => x.TorqueNm.HasValue)
            .WithMessage("Tork geçerli aralıkta olmalıdır.");

        RuleFor(x => x.FuelConsumptionLPer100Km)
            .InclusiveBetween(0, 50)
            .When(x => x.FuelConsumptionLPer100Km.HasValue)
            .WithMessage("Yakıt tüketimi geçerli aralıkta olmalıdır.");

        RuleFor(x => x.PreviousOwnerCount)
            .InclusiveBetween(0, 20)
            .When(x => x.PreviousOwnerCount.HasValue)
            .WithMessage("Sahip sayısı geçerli aralıkta olmalıdır.");

        RuleFor(x => x.HasAccidentRecord)
            .InclusiveBetween(0, 1)
            .When(x => x.HasAccidentRecord.HasValue)
            .WithMessage("Hasar kaydı 0 veya 1 olmalıdır.");

        RuleFor(x => x.HasServiceHistory)
            .InclusiveBetween(0, 1)
            .When(x => x.HasServiceHistory.HasValue)
            .WithMessage("Servis geçmişi 0 veya 1 olmalıdır.");
    }
}
