using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;

namespace RentalCar.Application.Services.Cars;

public sealed class NegotiationRangeService : INegotiationRangeService
{
    public NegotiationRangeResult Resolve(decimal? listedPrice, decimal? referencePrice, string priceLabel)
    {
        if (listedPrice is not > 0 || referencePrice is not > 0)
        {
            return new NegotiationRangeResult
            {
                Guidance = "Fiyat verisi yetersiz; teklif aralığı hesaplanamadı."
            };
        }

        decimal min;
        decimal max;

        if (IsExpensive(priceLabel))
        {
            min = Round(referencePrice.Value * 0.94m);
            max = Round(referencePrice.Value * 1.02m);
        }
        else if (priceLabel is "Piyasa Değerinde")
        {
            min = Round(listedPrice.Value * 0.95m);
            max = Round(listedPrice.Value * 0.99m);
        }
        else
        {
            min = Round(listedPrice.Value * 0.97m);
            max = Round(listedPrice.Value);
        }

        return new NegotiationRangeResult
        {
            MinPrice = min,
            MaxPrice = max,
            Guidance = $"Bu araç için mantıklı teklif aralığı yaklaşık {min:N0} TL - {max:N0} TL olabilir."
        };
    }

    private static bool IsExpensive(string label) =>
        label is "Biraz Pahalı" or "Pahalı" or "Çok Pahalı / Riskli";

    private static decimal Round(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
}
