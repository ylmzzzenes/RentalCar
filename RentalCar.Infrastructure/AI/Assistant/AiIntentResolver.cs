using System.Text.RegularExpressions;
using RentalCar.Application.Abstractions.AI.Assistant;
using RentalCar.Application.Contracts.AI.Assistant;

namespace RentalCar.Infrastructure.AI.Assistant;

public sealed class AiIntentResolver : IAiIntentResolver
{
    private static readonly string[] Brands =
    [
        "bmw", "mercedes", "audi", "toyota", "ford", "renault", "volkswagen", "vw", "honda", "hyundai",
        "fiat", "peugeot", "citroen", "opel", "nissan", "mazda", "kia", "dacia", "skoda", "seat", "cupra",
        "tesla", "leon", "octavia", "fabia", "corolla", "civic", "passat", "jetta", "polo", "clio", "megane", "egea", "focus", "fiesta"
    ];

    public AiIntentResult Resolve(string message, int? selectedCarId)
    {
        var n = (message ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(n))
            return new AiIntentResult { Intent = AiAssistantIntent.GeneralHelp };

        if (IsSmallTalk(n))
            return new AiIntentResult { Intent = AiAssistantIntent.GeneralHelp };

        if (ContainsAny(n, "sss", "iade", "iptal", "sigorta", "ehliyet", "depozito"))
            return new AiIntentResult { Intent = AiAssistantIntent.Faq };

        if (ContainsAny(n, "rezerv", "kirala", "kiralik", "kiralama", "rent"))
            return new AiIntentResult { Intent = AiAssistantIntent.RentalDisabled };

        if (ContainsAny(n, "karşılaştır", "karsilastir", "kıyasla", "kiyasla", "sepetteki", "fiyat performans", "fiyat/performans", "hangisi mantıklı"))
            return new AiIntentResult { Intent = AiAssistantIntent.CarComparison, CarNameHint = ExtractCarHint(n) };

        if (ContainsAny(n, "açıklama iyileştir", "aciklama iyilestir", "profesyonel açıklama", "bayi dili", "bayi diliyle", "açıklama yaz", "ilan metni"))
            return new AiIntentResult { Intent = AiAssistantIntent.DescriptionImprovement, CarNameHint = ExtractCarHint(n) };

        if (ContainsAny(n, "satıcıya ne", "saticiya ne", "ne sormalı", "ne sormali", "hangi sorular", "mesaj hazırla", "satıcıya sor"))
            return new AiIntentResult { Intent = AiAssistantIntent.SellerQuestions, CarNameHint = ExtractCarHint(n) };

        if (ContainsAny(n, "eksik bilgi", "ne eksik", "ilan yeterli", "yeterli mi", "bilgi durumu", "tamamlanma"))
            return new AiIntentResult { Intent = AiAssistantIntent.ListingCompletenessAnalysis, CarNameHint = ExtractCarHint(n) };

        if (ContainsAny(n, "guvenilir", "güvenilir", "guven skor", "güven skor", "riskli mi", "risk", "guvenilirlik", "güvenilirlik"))
            return new AiIntentResult { Intent = AiAssistantIntent.ReliabilityAnalysis, CarNameHint = ExtractCarHint(n) };

        if (ContainsAny(n, "ozetle", "özetle", "artilari", "artıları", "eksileri", "satin alinir", "satın alınır", "alinir mi", "alınır mı") &&
            !ContainsAny(n, "oner", "öner", "tavsiye"))
            return new AiIntentResult { Intent = AiAssistantIntent.ListingSummary, CarNameHint = ExtractCarHint(n) };

        if (ContainsAny(n, "fiyat analiz", "pahali", "pahalı", "ucuz mu", "uygun mu", "eder mi", "ne kadar", "tahmin", "piyasa", "deger", "değer", "kac tl", "kaç tl"))
            return new AiIntentResult
            {
                Intent = AiAssistantIntent.PriceAnalysis,
                CarNameHint = ExtractCarHint(n),
                MinPrice = ExtractMinPrice(n),
                MaxPrice = ExtractMaxPrice(n)
            };

        if (ContainsAny(n, "oner", "öner", "tavsiye", "bana ne alayim", "ne alayim", "uygun arac"))
            return new AiIntentResult
            {
                Intent = AiAssistantIntent.Recommendation,
                City = ExtractCity(n),
                FuelType = ExtractFuelKeyword(n),
                MaxPrice = ExtractMaxPrice(n)
            };

        if (IsListIntent(n))
            return new AiIntentResult { Intent = AiAssistantIntent.ListCars };

        return new AiIntentResult
        {
            Intent = AiAssistantIntent.SearchCars,
            SearchQuery = ExtractSearchQuery(n),
            City = ExtractCity(n),
            FuelType = ExtractFuelKeyword(n),
            VehicleType = ExtractVehicleType(n),
            MinPrice = ExtractMinPrice(n),
            MaxPrice = ExtractMaxPrice(n),
            MinYear = ExtractMinYear(n),
            MaxYear = ExtractMaxYear(n),
            MaxKm = ExtractMaxKm(n),
            CarNameHint = ExtractCarHint(n)
        };
    }

    private static bool IsListIntent(string n) =>
        ContainsAny(n, "ilanlari goster", "ilanları göster", "ilanlari getir", "ilanları getir", "araclari getir", "araçları getir",
            "satilik araclari", "satılık araçları", "mevcut ilan", "tum ilan", "tüm ilan", "listele", "listesi") &&
        !ContainsAny(n, "alti", "altı", "ustu", "üstü", "milyon", "bin tl", "dizel", "benzin", "otomatik");

    private static bool IsSmallTalk(string n) =>
        n.Length <= 14 && ContainsAny(n, "merhaba", "selam", "hey", "hi", "hello", "yardim", "yardım", "nasilsin", "nasılsın");

    private static string? ExtractSearchQuery(string n)
    {
        foreach (var brand in Brands)
        {
            if (n.Contains(brand, StringComparison.Ordinal))
                return brand;
        }

        var cleaned = n;
        foreach (var stop in new[] { "bana", "bir", "arac", "araç", "otomobil", "bul", "ara", "getir", "goster", "göster", "listele", "var", "mi", "mı", "lutfen", "lütfen" })
            cleaned = cleaned.Replace(stop, " ", StringComparison.Ordinal);

        var term = cleaned.Trim();
        return term.Length >= 2 ? term : null;
    }

    private static string? ExtractCarHint(string n)
    {
        foreach (var brand in Brands.OrderByDescending(b => b.Length))
        {
            if (!n.Contains(brand, StringComparison.Ordinal)) continue;
            var idx = n.IndexOf(brand, StringComparison.Ordinal);
            var slice = n[idx..Math.Min(n.Length, idx + 40)].Trim();
            return slice;
        }
        return null;
    }

    private static string? ExtractCity(string n)
    {
        var cities = new[] { "istanbul", "ankara", "izmir", "bursa", "antalya", "adana", "konya", "gaziantep", "kayseri", "mersin" };
        return cities.FirstOrDefault(n.Contains);
    }

    private static string? ExtractFuelKeyword(string n)
    {
        if (n.Contains("dizel")) return "Dizel";
        if (n.Contains("hibrit")) return "Hibrit";
        if (n.Contains("elektrik")) return "Elektrik";
        if (n.Contains("benzin") || n.Contains("lpg")) return "Benzin";
        return null;
    }

    private static string? ExtractVehicleType(string n)
    {
        if (n.Contains("suv")) return "SUV";
        if (n.Contains("sedan")) return "Sedan";
        if (n.Contains("hatch")) return "Hatchback";
        return null;
    }

    private static decimal? ExtractMaxPrice(string n)
    {
        if (!HasMoneyContext(n)) return null;
        if (ContainsAny(n, "alti", "altında", "altinda", "maks", "max", "kadar", "ustu", "üstü", "en fazla"))
            return ExtractLargestMoney(n);
        if (ContainsAny(n, "alti", "altında", "altinda") && n.Contains("milyon"))
            return ExtractLargestMoney(n);
        return ContainsAny(n, "en az", "minimum", "min ") ? null : ExtractLargestMoney(n);
    }

    private static decimal? ExtractMinPrice(string n)
    {
        if (!HasMoneyContext(n) && !ContainsAny(n, "en az", "minimum")) return null;
        if (ContainsAny(n, "en az", "minimum", "min ", "ustu", "üstü", "fazla"))
            return ExtractLargestMoney(n);
        return null;
    }

    private static int? ExtractMinYear(string n)
    {
        var m = Regex.Match(n, @"(\d{4})\s*(ustu|üstü|sonra|ve sonrasi|ve sonrası|>|\+)");
        if (m.Success && int.TryParse(m.Groups[1].Value, out var y)) return y;
        m = Regex.Match(n, @"(20\d{2})");
        if (m.Success && ContainsAny(n, "ustu", "üstü", "sonra") && int.TryParse(m.Groups[1].Value, out y)) return y;
        return null;
    }

    private static int? ExtractMaxYear(string n)
    {
        var m = Regex.Match(n, @"(\d{4})\s*(alti|altı|altinda|altında|oncesi|öncesi|<)");
        if (m.Success && int.TryParse(m.Groups[1].Value, out var y)) return y;
        return null;
    }

    private static int? ExtractMaxKm(string n)
    {
        var m = Regex.Match(n, @"(\d{1,3}(?:[.\s]\d{3})+|\d+)\s*km", RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        var raw = m.Groups[1].Value.Replace(".", "").Replace(" ", "");
        return int.TryParse(raw, out var km) ? km : null;
    }

    private static bool HasMoneyContext(string n) =>
        n.Contains("tl") || n.Contains("lira") || n.Contains("bin") || n.Contains("milyon") || n.Contains("butce") || n.Contains("bütçe");

    private static decimal? ExtractLargestMoney(string n)
    {
        decimal? best = null;
        foreach (Match m in Regex.Matches(n, @"(?<num>\d{1,3}(?:[.\s]\d{3})+|\d+)\s*(?<mul>bin|milyon|mi)?", RegexOptions.IgnoreCase))
        {
            var raw = m.Groups["num"].Value.Replace(".", "").Replace(" ", "");
            if (!decimal.TryParse(raw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var val))
                continue;
            var mul = m.Groups["mul"].Value.ToLowerInvariant();
            if (mul is "bin") val *= 1000;
            if (mul.Contains("milyon") || mul == "mi") val *= 1_000_000;
            if (!best.HasValue || val > best) best = val;
        }
        return best;
    }

    private static bool ContainsAny(string value, params string[] patterns) =>
        patterns.Any(p => value.Contains(p, StringComparison.Ordinal));
}
