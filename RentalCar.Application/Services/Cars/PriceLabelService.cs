using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;

namespace RentalCar.Application.Services.Cars;

public sealed class PriceLabelService : IPriceLabelService
{
    public PriceLabelResult Resolve(decimal? differencePercent)
    {
        if (differencePercent is null)
        {
            return new PriceLabelResult
            {
                Label = "Belirsiz",
                Severity = "neutral",
                Explanation = "İlan veya referans fiyat eksik olduğu için etiket üretilemedi."
            };
        }

        var p = differencePercent.Value;

        if (p <= -20m)
            return Label("Piyasanın Çok Altında", "warning",
                "Fiyat referans değerin oldukça altında. Bu avantaj olabilir ancak ilan doğruluğu, hasar kaydı ve satıcı güvenilirliği kontrol edilmeli.");

        if (p <= -10m)
            return Label("Uygun Fiyatlı", "success",
                "Fiyat benzer araçlara ve tahmine göre avantajlı görünüyor.");

        if (p <= 7m)
            return Label("Piyasa Değerinde", "neutral",
                "Fiyat referans değere yakın. Karar verirken araç kondisyonu, tramer ve bakım geçmişi belirleyici olur.");

        if (p <= 15m)
            return Label("Biraz Pahalı", "warning",
                "Fiyat referans değerin biraz üzerinde. Pazarlık yapılması mantıklı olabilir.");

        if (p <= 30m)
            return Label("Pahalı", "danger",
                "İlan fiyatı referans değerin belirgin şekilde üzerinde.");

        return Label("Çok Pahalı / Riskli", "danger",
            "Fiyat referans değerin çok üzerinde. Özel donanım, düşük km veya servis geçmişi yoksa dikkatli olunmalı.");
    }

    private static PriceLabelResult Label(string label, string severity, string explanation) => new()
    {
        Label = label,
        Severity = severity,
        Explanation = explanation
    };
}
