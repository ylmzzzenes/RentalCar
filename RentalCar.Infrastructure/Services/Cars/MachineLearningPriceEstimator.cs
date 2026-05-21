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
}
