using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.DescriptionAssistant;
using RentalCar.Domain.Entities;
using RentalCar.Infrastructure.AI.Assistant;
using RentalCar.Infrastructure.AI.Services;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class ListingDescriptionAssistantService : IListingDescriptionAssistantService
{
    private readonly LlmChatCompletionClient _llm;
    private readonly IConfiguration _configuration;
    private readonly ICarReadService _carRead;
    private readonly ILogger<ListingDescriptionAssistantService> _logger;

    public ListingDescriptionAssistantService(
        LlmChatCompletionClient llm,
        IConfiguration configuration,
        ICarReadService carRead,
        ILogger<ListingDescriptionAssistantService> logger)
    {
        _llm = llm;
        _configuration = configuration;
        _carRead = carRead;
        _logger = logger;
    }

    public async Task<ListingDescriptionImproveResult> ImproveDescriptionAsync(
        ListingDescriptionImproveRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateDescription(request.OriginalDescription);
        if (!validation.Success && string.IsNullOrWhiteSpace(request.OriginalDescription))
            return validation;

        var llmOpts = AssistantLlmOptionsResolver.Resolve(_configuration);
        if (string.IsNullOrWhiteSpace(llmOpts.ApiKey))
            return BuildTemplateResult(request, validation.DetectedIssues.ToList());

        try
        {
            var userPayload = BuildPayload(request);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(Math.Min(llmOpts.TimeoutSeconds, 30)));

            var response = await _llm.CompleteAsync(new LlmChatRequest(
                llmOpts.BaseUrl,
                llmOpts.ApiKey,
                llmOpts.Model,
                new[]
                {
                    ("system", DescriptionAssistantPrompt.SystemPrompt),
                    ("user", userPayload)
                },
                Temperature: 0.3,
                SiteUrl: llmOpts.SiteUrl,
                AppName: llmOpts.AppName), Math.Min(llmOpts.TimeoutSeconds, 30), cts.Token);

            if (response.Success && !string.IsNullOrWhiteSpace(response.Content))
            {
                var parsed = TryParseJson(response.Content);
                if (parsed != null)
                {
                    return new ListingDescriptionImproveResult
                    {
                        OriginalDescription = request.OriginalDescription,
                        ImprovedDescription = parsed.ImprovedDescription,
                        DetectedIssues = parsed.DetectedIssues,
                        AddedSuggestions = parsed.AddedSuggestions,
                        Warning = parsed.Warning,
                        Success = true
                    };
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Description improve LLM failed");
        }

        return BuildTemplateResult(request, validation.DetectedIssues.ToList());
    }

    public async Task<ListingDescriptionImproveResult> GenerateDescriptionAsync(
        int carId,
        DescriptionTone tone = DescriptionTone.Professional,
        CancellationToken cancellationToken = default)
    {
        var car = await _carRead.GetByIdAsync(carId, cancellationToken);
        if (car == null)
            return new ListingDescriptionImproveResult { Success = false, Warning = "Araç bulunamadı." };

        var req = MapFromCar(car, car.FullDescription ?? car.ShortDescription ?? "", tone);
        return await ImproveDescriptionAsync(req, cancellationToken);
    }

    public ListingDescriptionImproveResult ValidateDescription(string description)
    {
        var issues = new List<string>();
        if (string.IsNullOrWhiteSpace(description))
            issues.Add("Açıklama boş.");
        else
        {
            if (description.Length < 20)
                issues.Add("Açıklama çok kısa.");
            if (Regex.IsMatch(description, @"\b(hatasız|boyasız|emsalsiz|kaçırılmayacak)\b", RegexOptions.IgnoreCase))
                issues.Add("Abartılı veya kesin ifadeler kullanılmış; bilgi doğrulanmadan kullanmayın.");
        }

        return new ListingDescriptionImproveResult
        {
            OriginalDescription = description ?? "",
            ImprovedDescription = description ?? "",
            DetectedIssues = issues,
            Success = issues.Count == 0 || !issues.Contains("Açıklama boş.")
        };
    }

    private static ListingDescriptionImproveRequest MapFromCar(Car car, string desc, DescriptionTone tone) =>
        new()
        {
            CarId = car.Id,
            OriginalDescription = desc,
            Brand = car.CatalogBrand ?? car.Brand,
            Model = car.CatalogModelName ?? car.Model,
            Year = car.ModelYear,
            Mileage = car.OdometerKm,
            FuelType = car.FuelType.ToString(),
            Transmission = car.Transmission.ToString(),
            DamageInfo = car.HasAccidentRecord switch { 1 => "Var", 0 => "Yok", _ => null },
            PaintChangedInfo = car.BodyWorkNotes,
            ServiceHistory = car.HasServiceHistory switch { 1 => "Var", 0 => "Yok", _ => null },
            City = car.City,
            Tone = tone
        };

    private static string BuildPayload(ListingDescriptionImproveRequest r)
    {
        var tone = r.Tone switch
        {
            DescriptionTone.Friendly => "Samimi",
            DescriptionTone.DealerStyle => "Bayi dili",
            DescriptionTone.Short => "Kısa",
            DescriptionTone.Detailed => "Detaylı",
            _ => "Profesyonel"
        };
        return $"""
            Ton: {tone}
            Marka: {r.Brand ?? "—"}
            Model: {r.Model ?? "—"}
            Yıl: {r.Year?.ToString() ?? "—"}
            Kilometre: {r.Mileage?.ToString() ?? "—"}
            Yakıt: {r.FuelType ?? "—"}
            Vites: {r.Transmission ?? "—"}
            Şehir: {r.City ?? "—"}
            Tramer: {r.DamageInfo ?? "Belirtilmedi"}
            Değişen/Boya: {r.PaintChangedInfo ?? "Belirtilmedi"}
            Servis geçmişi: {r.ServiceHistory ?? "Belirtilmedi"}
            Mevcut açıklama:
            {r.OriginalDescription}
            """;
    }

    private static ListingDescriptionImproveResult BuildTemplateResult(
        ListingDescriptionImproveRequest r,
        List<string> issues)
    {
        var text = $"{r.Year} model {r.Brand} {r.Model}, {r.Mileage:N0} km'de, {r.FuelType} yakıt tipine ve {r.Transmission} vites yapısına sahiptir. " +
                   "Araç hakkında detaylı bilgi, ekspertiz ve bakım geçmişi için iletişime geçebilirsiniz.";
        if (!string.IsNullOrWhiteSpace(r.OriginalDescription))
            text = r.OriginalDescription.Trim() + " " + text;

        return new ListingDescriptionImproveResult
        {
            OriginalDescription = r.OriginalDescription,
            ImprovedDescription = text.Trim(),
            DetectedIssues = issues,
            AddedSuggestions = ["Tramer, ekspertiz ve bakım bilgisi ayrıca paylaşılabilir."],
            Warning = "LLM kullanılamadı; şablon açıklama üretildi.",
            Success = true
        };
    }

    private static ListingDescriptionImproveResult? TryParseJson(string content)
    {
        var json = ExtractJson(content);
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            return new ListingDescriptionImproveResult
            {
                ImprovedDescription = root.TryGetProperty("improvedDescription", out var imp) ? imp.GetString() ?? "" : "",
                DetectedIssues = ReadArray(root, "detectedIssues"),
                AddedSuggestions = ReadArray(root, "addedSuggestions"),
                Warning = root.TryGetProperty("warning", out var w) ? w.GetString() : null,
                Success = true
            };
        }
        catch
        {
            return null;
        }
    }

    private static List<string> ReadArray(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array)
            return [];
        return arr.EnumerateArray().Select(e => e.GetString() ?? "").Where(s => s.Length > 0).ToList();
    }

    private static string ExtractJson(string content)
    {
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        return start >= 0 && end > start ? content[start..(end + 1)] : content;
    }
}

internal static class DescriptionAssistantPrompt
{
    public const string SystemPrompt = """
        Sen CARSales platformunda çalışan profesyonel araç ilan açıklaması asistanısın.
        Görevin satıcının yazdığı araç açıklamasını daha net, güven veren, satış odaklı ve profesyonel hale getirmektir.
        Kurallar:
        - Verilmeyen bilgiyi uydurma.
        - Tramer yoktur deme, bilgi verilmemişse.
        - "Hatasız", "boyasız", "emsalsiz", "kaçırılmayacak" gibi kesin ve abartılı ifadeleri bilgi yoksa kullanma.
        - Türkçe yaz. Çok uzun yazma. Satış odaklı ama dürüst ol.
        Sadece şu JSON formatında cevap ver:
        {"improvedDescription":"...","detectedIssues":["..."],"addedSuggestions":["..."],"warning":"..."}
        """;
}
