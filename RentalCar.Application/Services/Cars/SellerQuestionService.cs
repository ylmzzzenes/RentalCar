using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.SellerQuestions;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Services.Cars;

public sealed class SellerQuestionService : ISellerQuestionService
{
    private static readonly SellerQuestionDto[] DefaultQuestions =
    [
        new() { Question = "Tramer kaydı var mı? Varsa tutarı nedir?", Category = "Hasar / Tramer", Reason = "Tramer bilgisi araç değerini doğrudan etkiler.", Priority = "High" },
        new() { Question = "Değişen veya boyalı parça var mı?", Category = "Hasar / Tramer", Reason = "Kaporta geçmişi fiyat ve güven algısını belirler.", Priority = "High" },
        new() { Question = "Güncel ekspertiz raporu mevcut mu?", Category = "Ekspertiz", Reason = "Bağımsız ekspertiz satın alma riskini azaltır.", Priority = "High" },
        new() { Question = "Son bakım ne zaman ve nerede yapıldı?", Category = "Bakım", Reason = "Bakım geçmişi gelecekteki maliyet tahminini kolaylaştırır.", Priority = "Medium" },
        new() { Question = "Fiyatta pazarlık payı var mı?", Category = "Fiyat / Pazarlık", Reason = "Pazarlık imkânı bütçe planlaması için önemlidir.", Priority = "Medium" }
    ];

    public Task<SellerQuestionResult> GenerateQuestionsAsync(Car car, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(car);

        var questions = new List<SellerQuestionDto>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Add(SellerQuestionDto q)
        {
            if (seen.Add(q.Question))
                questions.Add(q);
        }

        foreach (var d in DefaultQuestions)
            Add(d);

        if (car.HasAccidentRecord is null)
            Add(new SellerQuestionDto
            {
                Question = "Tramer kaydı var mı? Varsa tutarı nedir?",
                Category = "Hasar / Tramer",
                Reason = "İlanda tramer bilgisi belirtilmemiş.",
                Priority = "High"
            });

        if (string.IsNullOrWhiteSpace(car.BodyWorkNotes))
            Add(new SellerQuestionDto
            {
                Question = "Değişen veya boyalı parça var mı? Hangi bölgeler?",
                Category = "Hasar / Tramer",
                Reason = "Değişen/boya bilgisi paylaşılmamış.",
                Priority = "High"
            });

        var desc = $"{car.ShortDescription} {car.FullDescription}";
        if (!desc.Contains("ekspertiz", StringComparison.OrdinalIgnoreCase))
            Add(new SellerQuestionDto
            {
                Question = "Güncel ekspertiz raporu mevcut mu? Paylaşabilir misiniz?",
                Category = "Ekspertiz",
                Reason = "Ekspertiz durumu ilanda net değil.",
                Priority = "High"
            });

        if (car.HasServiceHistory != 1)
            Add(new SellerQuestionDto
            {
                Question = "Yetkili servis geçmişi var mı? Son bakım kayıtları mevcut mu?",
                Category = "Bakım",
                Reason = "Servis geçmişi belirtilmemiş veya yok denmiş.",
                Priority = "High"
            });

        if (!desc.Contains("muayene", StringComparison.OrdinalIgnoreCase))
            Add(new SellerQuestionDto
            {
                Question = "Muayene tarihi ne zamana kadar geçerli?",
                Category = "Evrak",
                Reason = "Muayene bilgisi ilanda yok.",
                Priority = "Medium"
            });

        var imageCount = car.ImageUrls?.Count(x => !string.IsNullOrWhiteSpace(x)) ?? 0;
        if (imageCount < 4)
            Add(new SellerQuestionDto
            {
                Question = "Aracın iç mekan, motor, lastik ve kilometre ekranı fotoğraflarını paylaşabilir misiniz?",
                Category = "Fotoğraf / Görsel",
                Reason = "Görsel sayısı sınırlı; detay fotoğraflar karar sürecini hızlandırır.",
                Priority = "Medium"
            });

        var descLen = (car.FullDescription?.Length ?? 0) + (car.ShortDescription?.Length ?? 0);
        if (descLen < 80)
            Add(new SellerQuestionDto
            {
                Question = "Aracın kullanım geçmişi ve mevcut durumu hakkında daha detaylı bilgi verebilir misiniz?",
                Category = "Kullanım geçmişi",
                Reason = "İlan açıklaması kısa veya belirsiz.",
                Priority = "Medium"
            });

        if (car.ListedPrice is > 0 && car.PredictedPriceMid is > 0 && car.ListedPrice > car.PredictedPriceMid * 1.08m)
            Add(new SellerQuestionDto
            {
                Question = "Fiyatta pazarlık payı var mı? Son teklif aralığınız nedir?",
                Category = "Fiyat / Pazarlık",
                Reason = "İlan fiyatı tahmini değerin üzerinde görünüyor.",
                Priority = "High"
            });

        var ordered = questions
            .OrderByDescending(q => q.Priority == "High")
            .ThenBy(q => q.Category)
            .Take(12)
            .ToList();

        var copyText = BuildCopyText(ordered);
        var summary = ordered.Count >= 5
            ? "Eksik bilgilere göre satıcıya sorulması önerilen sorular hazırlandı."
            : "Temel kontrol soruları ve ilana özel ek sorular listelendi.";

        return Task.FromResult(new SellerQuestionResult
        {
            CarId = car.Id,
            Questions = ordered,
            Summary = summary,
            CopyText = copyText
        });
    }

    private static string BuildCopyText(IReadOnlyList<SellerQuestionDto> questions)
    {
        var lines = new List<string> { "Merhaba, araçla ilgili birkaç bilgi rica ediyorum:", "" };
        for (var i = 0; i < questions.Count; i++)
            lines.Add($"{i + 1}. {questions[i].Question}");
        lines.Add("");
        lines.Add("Teşekkürler.");
        return string.Join(Environment.NewLine, lines);
    }
}
