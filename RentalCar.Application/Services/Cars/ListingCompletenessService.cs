using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.ListingCompleteness;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;

namespace RentalCar.Application.Services.Cars;

public sealed class ListingCompletenessService : IListingCompletenessService
{
    public Task<ListingCompletenessResult> AnalyzeAsync(Car car, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(car);

        var missingCritical = new List<string>();
        var missingOptional = new List<string>();
        var positive = new List<string>();
        var warnings = new List<string>();
        var suggestions = new List<string>();
        var score = 0;

        var brand = FirstNonEmpty(car.CatalogBrand, car.Brand);
        var model = FirstNonEmpty(car.Model, car.CatalogModelName);
        if (!string.IsNullOrWhiteSpace(brand) && !string.IsNullOrWhiteSpace(model))
        {
            score += 10;
            positive.Add("Marka ve model bilgisi mevcut");
        }
        else
            missingCritical.Add("Marka veya model bilgisi eksik");

        if (car.ModelYear is > 1900)
        {
            score += 5;
            positive.Add("Model yılı belirtilmiş");
        }
        else
            missingCritical.Add("Model yılı belirtilmemiş");

        if (car.OdometerKm is > 0)
        {
            score += 5;
            positive.Add("Kilometre bilgisi mevcut");
        }
        else
            missingCritical.Add("Kilometre bilgisi belirtilmemiş");

        if (car.FuelType != FuelType.None)
        {
            score += 4;
            positive.Add("Yakıt tipi belirtilmiş");
        }
        else
            missingCritical.Add("Yakıt tipi belirtilmemiş");

        if (car.Transmission != Gear.None)
        {
            score += 4;
            positive.Add("Vites tipi belirtilmiş");
        }
        else
            missingCritical.Add("Vites tipi belirtilmemiş");

        if (car.ListedPrice is > 0)
        {
            score += 10;
            positive.Add("Fiyat bilgisi mevcut");
        }
        else
            missingCritical.Add("İlan fiyatı belirtilmemiş");

        if (!string.IsNullOrWhiteSpace(car.City))
        {
            score += 3;
            positive.Add("Şehir bilgisi mevcut");
        }
        else
            missingCritical.Add("Şehir bilgisi belirtilmemiş");

        var imageCount = car.ImageUrls?.Count(x => !string.IsNullOrWhiteSpace(x)) ?? 0;
        if (imageCount >= 3)
        {
            score += 15;
            positive.Add($"Araç görselleri yeterli ({imageCount} adet)");
        }
        else if (imageCount >= 1)
        {
            score += 8;
            warnings.Add("Görsel sayısı sınırlı; daha fazla fotoğraf güveni artırır");
            missingOptional.Add("Yeterli sayıda araç fotoğrafı eklenmemiş (önerilen: 3+)");
        }
        else
            missingCritical.Add("Araç görseli eklenmemiş");

        var descLen = (car.FullDescription?.Length ?? 0) + (car.ShortDescription?.Length ?? 0);
        if (descLen >= 120)
        {
            score += 10;
            positive.Add("Araç açıklaması yeterli uzunlukta");
        }
        else if (descLen >= 40)
        {
            score += 5;
            warnings.Add("Açıklama kısa; detay eklenmesi önerilir");
            missingOptional.Add("Açıklama daha detaylandırılabilir");
        }
        else
            missingCritical.Add("Açıklama eksik veya çok kısa");

        if (car.HasAccidentRecord == 1)
        {
            score += 5;
            positive.Add("Hasar kaydı bilgisi belirtilmiş");
            if (car.TaxAmount is null or <= 0)
                missingOptional.Add("Tramer tutarı belirtilmemiş");
        }
        else if (car.HasAccidentRecord == 0)
        {
            score += 7;
            positive.Add("Hasar kaydı olmadığı belirtilmiş");
        }
        else
            missingCritical.Add("Tramer / hasar kaydı bilgisi belirtilmemiş");

        if (!string.IsNullOrWhiteSpace(car.BodyWorkNotes))
        {
            score += 5;
            positive.Add("Değişen / boya bilgisi paylaşılmış");
        }
        else if (car.HasAccidentRecord != 0)
            missingOptional.Add("Değişen veya boyalı parça bilgisi belirtilmemiş");
        else
            missingOptional.Add("Değişen veya boyalı parça durumu belirtilmemiş");

        if (car.HasServiceHistory == 1)
        {
            score += 5;
            positive.Add("Servis geçmişi belirtilmiş");
        }
        else if (car.HasServiceHistory == 0)
            score += 3;
        else
            missingCritical.Add("Servis / bakım geçmişi belirtilmemiş");

        if (DescContains(car, "ekspertiz"))
        {
            score += 5;
            positive.Add("Ekspertiz bilgisi açıklamada geçiyor");
        }
        else
            missingCritical.Add("Ekspertiz raporu belirtilmemiş");

        if (DescContains(car, "muayene"))
            score += 3;
        else
            missingOptional.Add("Muayene tarihi belirtilmemiş");

        if (DescContains(car, "lastik"))
            score += 2;
        else
            missingOptional.Add("Lastik durumu belirtilmemiş");

        if (DescContains(car, "garanti"))
            score += 2;
        else
            missingOptional.Add("Garanti durumu belirtilmemiş");

        if (car.SellerType != ListingSellerType.Belirtilmedi)
        {
            score += 3;
            positive.Add("İlan sahibi tipi belirtilmiş");
        }
        else
            missingOptional.Add("Araç sahibinden mi / bayi mi belirtilmemiş");

        if (car.TradeInAccepted)
            score += 2;
        else
            missingOptional.Add("Takas uygunluğu belirtilmemiş");

        if (car.BodyType != BodyType.None || !string.IsNullOrWhiteSpace(car.BodyStyleLabel))
            score += 2;
        else
            missingOptional.Add("Kasa tipi belirtilmemiş");

        if (!string.IsNullOrWhiteSpace(car.Color))
            score += 2;
        else
            missingOptional.Add("Renk belirtilmemiş");

        if (!string.IsNullOrWhiteSpace(car.TrimPackage) || !string.IsNullOrWhiteSpace(car.TrimLevelLabel))
            score += 2;
        else
            missingOptional.Add("Donanım / paket bilgisi belirtilmemiş");

        if (car.EnginePowerHp is > 0 || car.EngineDisplacementLiters is > 0)
            score += 2;
        else
            missingOptional.Add("Motor bilgisi sınırlı");

        score = Math.Clamp(score, 0, 100);
        var label = MapLabel(score);

        if (missingCritical.Count > 0)
            suggestions.Add("Satın alma kararı için tramer, ekspertiz ve servis bilgilerini netleştirin.");
        if (imageCount < 3)
            suggestions.Add("İç mekan, kilometre ekranı ve motor bölümü fotoğrafları ekleyin.");

        var summary = BuildSummary(score, label, missingCritical.Count, missingOptional.Count);

        return Task.FromResult(new ListingCompletenessResult
        {
            CarId = car.Id,
            CompletenessScore = score,
            CompletenessLabel = label,
            MissingCriticalFields = missingCritical,
            MissingOptionalFields = missingOptional.Take(6).ToList(),
            PositiveFields = positive.Take(6).ToList(),
            Warnings = warnings,
            Summary = summary,
            Suggestions = suggestions.Take(4).ToList()
        });
    }

    public async Task<CompleteListingPlan> BuildCompletionPlanAsync(Car car, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(car);
        var analysis = await AnalyzeAsync(car, cancellationToken);
        var fields = new List<ListingCompletionField>();
        var descSuggestions = new List<string>();

        if (string.IsNullOrWhiteSpace(car.City))
            fields.Add(Field("city", "Şehir", "text", true, "Örn. İstanbul, Ankara"));

        if (car.HasAccidentRecord is null)
            fields.Add(Field("hasAccidentRecord", "Hasar / tramer kaydı", "select-accident", true, "Yok / Var / Belirtilmedi"));
        else if (car.HasAccidentRecord == 1 && car.TaxAmount is null or <= 0)
            fields.Add(Field("taxAmount", "Tramer tutarı (TL)", "number", false, "İsteğe bağlı tutar"));

        if (string.IsNullOrWhiteSpace(car.BodyWorkNotes))
            fields.Add(Field("bodyWorkNotes", "Değişen / boyalı parça", "text", car.HasAccidentRecord == 1,
                "Örn. Sol arka çamurluk boyalı veya değişensiz"));

        if (car.HasServiceHistory is null)
            fields.Add(Field("hasServiceHistory", "Servis / bakım geçmişi", "select-service", true, null));

        var descLen = (car.FullDescription?.Length ?? 0) + (car.ShortDescription?.Length ?? 0);
        if (descLen < 120)
            fields.Add(Field("fullDescription", "İlan açıklaması", "textarea", descLen < 40,
                "En az 120 karakter önerilir; ekspertiz ve bakım bilgisi ekleyin."));

        if (string.IsNullOrWhiteSpace(car.TrimPackage) && string.IsNullOrWhiteSpace(car.TrimLevelLabel))
            fields.Add(Field("trimPackage", "Donanım / paket", "text", false, "Örn. Comfort, Premium"));

        if (string.IsNullOrWhiteSpace(car.Color))
            fields.Add(Field("color", "Renk", "text", false, null));

        if (car.SellerType == ListingSellerType.Belirtilmedi)
            fields.Add(Field("sellerType", "Kimden", "select-seller", false, null));

        if (!car.TradeInAccepted)
            fields.Add(Field("tradeInAccepted", "Takasa uygun", "checkbox", false, null));

        if (!DescContains(car, "ekspertiz"))
        {
            descSuggestions.Add("Güncel ekspertiz raporu talep üzerine paylaşılabilir.");
            fields.Add(Field("appendExpertiseNote", "Açıklamaya ekspertiz notu ekle", "checkbox-desc", true, null));
        }

        if (!DescContains(car, "muayene"))
        {
            descSuggestions.Add("Muayene geçerlilik tarihi iletişimde paylaşılabilir.");
            fields.Add(Field("appendInspectionNote", "Açıklamaya muayene notu ekle", "checkbox-desc", false, null));
        }

        if (!DescContains(car, "lastik"))
        {
            descSuggestions.Add("Lastik durumu (diş derinliği / mevsim) bilgisi eklenebilir.");
            fields.Add(Field("appendTireNote", "Açıklamaya lastik notu ekle", "checkbox-desc", false, null));
        }

        if (!DescContains(car, "garanti"))
        {
            descSuggestions.Add("Garanti durumu belirtilebilir.");
            fields.Add(Field("appendWarrantyNote", "Açıklamaya garanti notu ekle", "checkbox-desc", false, null));
        }

        var imageCount = car.ImageUrls?.Count(x => !string.IsNullOrWhiteSpace(x)) ?? 0;
        if (imageCount < 3)
            fields.Add(Field("photos", "Ek fotoğraf yükle", "file", imageCount == 0,
                "En az 3 fotoğraf önerilir (iç mekan, km ekranı, motor)."));

        return new CompleteListingPlan
        {
            CarId = car.Id,
            Title = $"{car.CatalogBrand ?? car.Brand} {car.CatalogModelName ?? car.Model}".Trim(),
            CompletenessScore = analysis.CompletenessScore,
            CompletenessLabel = analysis.CompletenessLabel,
            Fields = fields,
            DescriptionAppendSuggestions = descSuggestions
        };
    }

    public Task<ListingCompletenessResult> ApplyCompletionAsync(
        Car car,
        CompleteListingUpdate update,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(car);
        ArgumentNullException.ThrowIfNull(update);

        if (!string.IsNullOrWhiteSpace(update.City))
            car.City = update.City.Trim();

        if (update.HasAccidentRecord is 0 or 1)
            car.HasAccidentRecord = update.HasAccidentRecord;

        if (update.TaxAmount is > 0)
            car.TaxAmount = update.TaxAmount;

        if (!string.IsNullOrWhiteSpace(update.BodyWorkNotes))
            car.BodyWorkNotes = update.BodyWorkNotes.Trim();

        if (update.HasServiceHistory is 0 or 1)
            car.HasServiceHistory = update.HasServiceHistory;

        if (!string.IsNullOrWhiteSpace(update.TrimPackage))
            car.TrimPackage = update.TrimPackage.Trim();

        if (!string.IsNullOrWhiteSpace(update.Color))
            car.Color = update.Color.Trim();

        if (!string.IsNullOrWhiteSpace(update.SellerType) &&
            Enum.TryParse<ListingSellerType>(update.SellerType, true, out var seller))
            car.SellerType = seller;

        if (update.TradeInAccepted == true)
            car.TradeInAccepted = true;

        var desc = FirstNonEmpty(car.FullDescription, car.ShortDescription) ?? "";
        if (!string.IsNullOrWhiteSpace(update.FullDescription))
            desc = update.FullDescription.Trim();

        if (update.AppendExpertiseNote && !desc.Contains("ekspertiz", StringComparison.OrdinalIgnoreCase))
            desc = AppendLine(desc, "Güncel ekspertiz raporu talep üzerine paylaşılabilir.");
        if (update.AppendInspectionNote && !desc.Contains("muayene", StringComparison.OrdinalIgnoreCase))
            desc = AppendLine(desc, "Muayene geçerlilik tarihi iletişimde paylaşılabilir.");
        if (update.AppendTireNote && !desc.Contains("lastik", StringComparison.OrdinalIgnoreCase))
            desc = AppendLine(desc, "Lastik durumu (diş derinliği / mevsim) bilgisi eklenebilir.");
        if (update.AppendWarrantyNote && !desc.Contains("garanti", StringComparison.OrdinalIgnoreCase))
            desc = AppendLine(desc, "Garanti durumu belirtilebilir.");

        car.FullDescription = desc;
        if (desc.Length > 0)
            car.ShortDescription = desc.Length > 160 ? desc[..160] : desc;

        InferFromDescription(car);
        car.ModifiedOn = DateTime.UtcNow;

        return AnalyzeAsync(car, cancellationToken);
    }

    private static void InferFromDescription(Car car)
    {
        var text = $"{car.ShortDescription} {car.FullDescription}".ToLowerInvariant();
        if (car.HasAccidentRecord is null)
        {
            if (text.Contains("tramer yok", StringComparison.Ordinal) || text.Contains("hasar kaydı yok", StringComparison.Ordinal))
                car.HasAccidentRecord = 0;
            else if (text.Contains("tramer", StringComparison.Ordinal) || text.Contains("hasar kaydı var", StringComparison.Ordinal))
                car.HasAccidentRecord = 1;
        }

        if (car.HasServiceHistory is null)
        {
            if (text.Contains("servis geçmişi var", StringComparison.Ordinal) || text.Contains("yetkili servis", StringComparison.Ordinal))
                car.HasServiceHistory = 1;
            else if (text.Contains("servis geçmişi yok", StringComparison.Ordinal))
                car.HasServiceHistory = 0;
        }

        if (string.IsNullOrWhiteSpace(car.BodyWorkNotes))
        {
            if (text.Contains("değişensiz", StringComparison.Ordinal) || text.Contains("boyasız", StringComparison.Ordinal))
                car.BodyWorkNotes = "Satıcı beyanı: değişen/boya yok.";
        }
    }

    private static string AppendLine(string desc, string line)
    {
        if (desc.Contains(line, StringComparison.OrdinalIgnoreCase))
            return desc;
        return string.IsNullOrWhiteSpace(desc) ? line : desc.TrimEnd() + Environment.NewLine + line;
    }

    private static ListingCompletionField Field(string key, string label, string inputType, bool critical, string? help) =>
        new() { Key = key, Label = label, InputType = inputType, IsCritical = critical, HelpText = help };

    private static string MapLabel(int score) => score switch
    {
        <= 40 => "Eksik",
        <= 65 => "Orta",
        <= 85 => "İyi",
        _ => "Çok İyi"
    };

    private static string BuildSummary(int score, string label, int criticalCount, int optionalCount)
    {
        if (criticalCount == 0 && optionalCount <= 2)
            return $"Bu ilan verilen bilgilere göre {label.ToLowerInvariant()} düzeyde; temel ve kritik alanlar büyük ölçüde dolu (skor: {score}/100).";
        if (criticalCount > 0)
            return $"Bu ilan temel bilgiler açısından kısmen yeterli ancak {criticalCount} kritik alan eksik; satın alma kararı için ek bilgi gerekir (skor: {score}/100).";
        return $"Bu ilan {label.ToLowerInvariant()} seviyede; bazı opsiyonel detaylar eklenebilir (skor: {score}/100).";
    }

    private static bool DescContains(Car car, string keyword)
    {
        var text = $"{car.ShortDescription} {car.FullDescription}".ToLowerInvariant();
        return text.Contains(keyword, StringComparison.Ordinal);
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var v in values)
            if (!string.IsNullOrWhiteSpace(v))
                return v.Trim();
        return null;
    }
}
