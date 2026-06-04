using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Dtos.AI;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;
using RentalCar.Infrastructure.AI.Services;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class MachineLearningPriceEstimator : IMachineLearningPriceEstimator
{
    private readonly PricingApiClient? _pricingApiClient;
    private readonly PriceAnalysisOptions _options;
    private readonly ILogger<MachineLearningPriceEstimator> _logger;

    public MachineLearningPriceEstimator(
        IOptions<PriceAnalysisOptions> options,
        ILogger<MachineLearningPriceEstimator> logger,
        IConfiguration configuration,
        PricingApiClient? pricingApiClient = null)
    {
        _options = options.Value;
        _logger = logger;
        _pricingApiClient = pricingApiClient;

        var baseUrl = configuration["AiApi:BaseUrl"];
        IsConfigured = _options.MachineLearningEnabled
            && !string.IsNullOrWhiteSpace(baseUrl)
            && _pricingApiClient is not null;
    }

    public bool IsConfigured { get; }

    public async Task<MachineLearningPriceEstimate> TryEstimateAsync(Car car, CancellationToken cancellationToken = default)
    {
        if (!IsConfigured || _pricingApiClient is null)
        {
            return new MachineLearningPriceEstimate
            {
                IsAvailable = false,
                UnavailableReason = "ML modeli henüz aktif değil veya endpoint yapılandırılmadı."
            };
        }

        try
        {
            var predict = await _pricingApiClient.PredictAsync(MapCarToPredict(car), cancellationToken);
            var mid = predict.Mid ?? predict.Prediction;
            if (mid is null or <= 0)
            {
                return new MachineLearningPriceEstimate
                {
                    IsAvailable = false,
                    UnavailableReason = "ML servisi geçerli tahmin döndürmedi."
                };
            }

            return new MachineLearningPriceEstimate
            {
                IsAvailable = true,
                Mid = mid,
                Min = predict.Low ?? Math.Round(mid.Value * 0.9m, 0),
                Max = predict.High ?? Math.Round(mid.Value * 1.1m, 0)
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ML price estimate failed for car {CarId}", car.Id);
            return new MachineLearningPriceEstimate
            {
                IsAvailable = false,
                UnavailableReason = "ML servisine ulaşılamadı; kural tabanlı analiz kullanıldı."
            };
        }
    }

    private static PredictRequestDto MapCarToPredict(Car car) => new()
    {
        id = car.Id > 0 ? car.Id.ToString() : null,
        brand = car.CatalogBrand ?? car.Brand,
        model = car.CatalogModelName ?? car.Model,
        series = car.Series,
        version = car.TrimPackage,
        year = car.ModelYear,
        kilometer = car.OdometerKm,
        fuel_type = car.FuelType.ToString(),
        transmission = car.Transmission.ToString(),
        body_type = car.BodyStyleLabel ?? car.BodyType.ToString(),
        engine_volume = car.EngineDisplacementLiters,
        engine_power = car.EnginePowerHp,
        color = car.Color,
        city = car.City,
        seller_type = car.SellerType.ToString(),
        tramer_amount = car.HasAccidentRecord == 1 ? car.TaxAmount : null,
        description = FirstNonEmpty(car.FullDescription, car.ShortDescription, car.BodyWorkNotes),
        price = car.ListedPrice.HasValue ? (double)car.ListedPrice.Value : null,
        paint_changed_parts = CountBodyWorkParts(car.BodyWorkNotes),
        painted_parts_count = CountBodyWorkParts(car.BodyWorkNotes),
        marka = car.CatalogBrand ?? car.Brand ?? "Bilinmiyor",
        model_adi = car.CatalogModelName ?? car.Model ?? "Bilinmiyor",
        paket = car.Series ?? "Standard",
        yil = car.ModelYear ?? 0,
        kilometre = car.OdometerKm ?? 0,
        yakitTuru = car.FuelType.ToString(),
        vites = car.Transmission.ToString(),
        sanziman_kodu = car.Transmission == Gear.Otomatik ? "AT" : "MT",
        renk = car.Color ?? "Bilinmiyor",
        sehir = car.City,
        kasaTipi = car.BodyType.ToString(),
        hasarKaydi = car.HasAccidentRecord,
        servisGecmisi = car.HasServiceHistory,
        sahipSayisi = car.PreviousOwnerCount,
        motorGuc_hp = car.EnginePowerHp,
        tork_nm = car.TorqueNm,
        lt_100km = (double)(car.FuelConsumptionLPer100Km ?? 0),
        motorHacmi = (double)(car.EngineDisplacementLiters ?? 0)
    };

    private static double? CountBodyWorkParts(string? bodyWorkNotes)
    {
        if (string.IsNullOrWhiteSpace(bodyWorkNotes))
            return null;

        var separators = new[] { ',', ';', '/', '|', '+', '\n', '\r' };
        return bodyWorkNotes
            .Split(separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Length;
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        }

        return null;
    }
}
