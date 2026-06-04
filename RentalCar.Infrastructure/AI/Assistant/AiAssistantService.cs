using System.Text.Json;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.Abstractions.AI.Assistant;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.AI.Assistant;
using RentalCar.Application.Contracts.Cars.DescriptionAssistant;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;

namespace RentalCar.Infrastructure.AI.Assistant;

public sealed class AiAssistantService : IAiAssistantService
{
    private const int MaxCars = 8;

    private readonly IAiIntentResolver _intentResolver;
    private readonly AiCarQueryService _carQuery;
    private readonly ICarPriceAnalysisService _priceAnalysisService;
    private readonly ICarListingReliabilityService _reliabilityService;
    private readonly ICarInteractionService _interactionService;
    private readonly IFaqService _faqService;
    private readonly AiAssistantComposer _composer;
    private readonly IListingCompletenessService _completenessService;
    private readonly ISellerQuestionService _sellerQuestionService;
    private readonly IListingDescriptionAssistantService _descriptionAssistant;
    private readonly ICarComparisonService _comparisonService;
    private readonly ICarComparisonNarrativeService _comparisonNarrative;

    public AiAssistantService(
        IAiIntentResolver intentResolver,
        AiCarQueryService carQuery,
        ICarPriceAnalysisService priceAnalysisService,
        ICarListingReliabilityService reliabilityService,
        ICarInteractionService interactionService,
        IFaqService faqService,
        AiAssistantComposer composer,
        IListingCompletenessService completenessService,
        ISellerQuestionService sellerQuestionService,
        IListingDescriptionAssistantService descriptionAssistant,
        ICarComparisonService comparisonService,
        ICarComparisonNarrativeService comparisonNarrative)
    {
        _intentResolver = intentResolver;
        _carQuery = carQuery;
        _priceAnalysisService = priceAnalysisService;
        _reliabilityService = reliabilityService;
        _interactionService = interactionService;
        _faqService = faqService;
        _composer = composer;
        _completenessService = completenessService;
        _sellerQuestionService = sellerQuestionService;
        _descriptionAssistant = descriptionAssistant;
        _comparisonService = comparisonService;
        _comparisonNarrative = comparisonNarrative;
    }

    public async Task<AiAssistantResponse> HandleAsync(AiAssistantRequest request, CancellationToken cancellationToken = default)
    {
        var message = (request.Message ?? string.Empty).Trim();
        var intentResult = _intentResolver.Resolve(message, request.SelectedCarId);

        return intentResult.Intent switch
        {
            AiAssistantIntent.RentalDisabled => RentalDisabledResponse(),
            AiAssistantIntent.GeneralHelp => await GeneralHelpAsync(message, cancellationToken),
            AiAssistantIntent.Faq => FaqResponse(message),
            AiAssistantIntent.ListCars => await ListCarsAsync(message, cancellationToken),
            AiAssistantIntent.SearchCars => await SearchCarsAsync(message, intentResult, cancellationToken),
            AiAssistantIntent.PriceAnalysis => await PriceAnalysisAsync(message, request, intentResult, cancellationToken),
            AiAssistantIntent.ReliabilityAnalysis => await ReliabilityAsync(message, request, intentResult, cancellationToken),
            AiAssistantIntent.Recommendation => await RecommendAsync(message, request, intentResult, cancellationToken),
            AiAssistantIntent.ListingSummary => await ListingSummaryAsync(message, request, intentResult, cancellationToken),
            AiAssistantIntent.ListingCompletenessAnalysis => await CompletenessAsync(message, request, intentResult, cancellationToken),
            AiAssistantIntent.SellerQuestions => await SellerQuestionsAsync(message, request, intentResult, cancellationToken),
            AiAssistantIntent.DescriptionImprovement => await DescriptionImproveAsync(message, request, intentResult, cancellationToken),
            AiAssistantIntent.CarComparison => await ComparisonAsync(message, request, cancellationToken),
            _ => await GeneralHelpAsync(message, cancellationToken)
        };
    }

    private async Task<AiAssistantResponse> ListCarsAsync(string message, CancellationToken ct)
    {
        var cars = await _carQuery.ListRecentAsync(MaxCars, ct);
        var dtos = cars.Select(c => AiCarQueryService.MapCar(c)).ToList();
        var facts = JsonSerializer.Serialize(new { intent = "list_cars", count = dtos.Count, cars = dtos });
        var text = await _composer.ComposeAsync(message, facts, ct);
        return new AiAssistantResponse
        {
            Message = text,
            Intent = nameof(AiAssistantIntent.ListCars),
            Cars = dtos,
            FollowUpQuestions = FollowUpsForCars()
        };
    }

    private async Task<AiAssistantResponse> SearchCarsAsync(string message, AiIntentResult intent, CancellationToken ct)
    {
        var cars = await _carQuery.SearchAsync(intent, MaxCars, ct);
        var dtos = cars.Select(c => AiCarQueryService.MapCar(c)).ToList();
        if (dtos.Count == 0)
        {
            return new AiAssistantResponse
            {
                Message = "Bu kriterlere uygun onaylı ilan bulamadım. Marka, şehir veya bütçeyi değiştirmeyi deneyin.",
                Intent = nameof(AiAssistantIntent.SearchCars),
                Success = true,
                Suggestions = new List<string> { "Tüm ilanları göster", "İstanbul dizel araçlar", "1 milyon altı SUV" }
            };
        }

        var facts = JsonSerializer.Serialize(new { intent = "search_cars", filters = intent, count = dtos.Count, cars = dtos });
        var text = await _composer.ComposeAsync(message, facts, ct);
        return new AiAssistantResponse
        {
            Message = text,
            Intent = nameof(AiAssistantIntent.SearchCars),
            Cars = dtos,
            Suggestions = BuildFilterSuggestions(intent),
            FollowUpQuestions = FollowUpsForCars()
        };
    }

    private async Task<AiAssistantResponse> PriceAnalysisAsync(string message, AiAssistantRequest request, AiIntentResult intent, CancellationToken ct)
    {
        var car = await _carQuery.ResolveCarAsync(request.SelectedCarId, intent.CarNameHint, ct);
        if (car is null)
        {
            return new AiAssistantResponse
            {
                Message = "Fiyat analizi için bir ilan seçin veya marka/model yazın (ör. \"Leon fiyat analizi\"). Detay sayfasındayken de sorabilirsiniz.",
                Intent = nameof(AiAssistantIntent.PriceAnalysis),
                Success = false,
                FollowUpQuestions = new List<string> { "Tüm ilanları göster", "1 milyon altı araçlar" }
            };
        }

        var rel = await _reliabilityService.CalculateAsync(car, ct);
        var analysis = await _priceAnalysisService.AnalyzeAsync(car, null, rel.Score, includeNarrative: true, ct);
        var dto = MapPriceDto(analysis);

        var replyText = BuildPriceAnalysisMessage(analysis);
        return new AiAssistantResponse
        {
            Message = replyText,
            Intent = nameof(AiAssistantIntent.PriceAnalysis),
            PriceAnalysis = dto,
            Cars = new List<CarAssistantDto> { AiCarQueryService.MapCar(car, predicted: analysis.PredictedPrice) },
            FollowUpQuestions = new List<string> { "Bu ilanın güvenilirliği nasıl?", "Benzer fiyatlı başka araçlar var mı?" }
        };
    }

    private async Task<AiAssistantResponse> ReliabilityAsync(string message, AiAssistantRequest request, AiIntentResult intent, CancellationToken ct)
    {
        var car = await _carQuery.ResolveCarAsync(request.SelectedCarId, intent.CarNameHint, ct);
        if (car is null)
        {
            return new AiAssistantResponse
            {
                Message = "Güvenilirlik analizi için ilan adı veya detay sayfasından sorun.",
                Intent = nameof(AiAssistantIntent.ReliabilityAnalysis),
                Success = false
            };
        }

        var rel = await _reliabilityService.CalculateAsync(car, ct);
        var risks = rel.Factors.Where(f => f.Subscore < 50).Select(f => f.DisplayName + (string.IsNullOrWhiteSpace(f.Note) ? "" : ": " + f.Note)).Take(4).ToList();
        var positives = rel.Factors.Where(f => f.Subscore >= 70).Select(f => f.DisplayName).Take(4).ToList();

        var dto = new ReliabilityAnalysisDto
        {
            CarId = car.Id,
            Title = AiCarQueryService.MapCar(car).Title,
            Score = rel.Score,
            Label = rel.TrustLevelTr,
            RiskFactors = risks,
            PositiveFactors = positives,
            Summary = rel.UserExplanation
        };

        var facts = JsonSerializer.Serialize(new { intent = "reliability_analysis", reliability_summary = dto });
        var text = await _composer.ComposeAsync(message, facts, ct);
        return new AiAssistantResponse
        {
            Message = text,
            Intent = nameof(AiAssistantIntent.ReliabilityAnalysis),
            ReliabilityAnalysis = dto,
            Cars = new List<CarAssistantDto> { AiCarQueryService.MapCar(car, reliabilityScore: rel.Score) },
            FollowUpQuestions = new List<string> { "Bu aracın fiyatı uygun mu?", "İlanı özetle" }
        };
    }

    private async Task<AiAssistantResponse> RecommendAsync(string message, AiAssistantRequest request, AiIntentResult intent, CancellationToken ct)
    {
        var candidates = await _carQuery.LoadCandidatesForRecommendationAsync(intent.City, intent.MaxPrice, ct);
        List<Car> picks;

        if (!string.IsNullOrWhiteSpace(request.UserId))
        {
            var favorites = await _carQuery.LoadUserFavoritesAsync(request.UserId, ct);
            picks = favorites.Count > 0
                ? await _interactionService.RecommendFromFavoritesAsync(favorites, candidates, MaxCars, ct)
                : await _interactionService.RecommendByCriteriaAsync(candidates, message, MaxCars, ct);
        }
        else
        {
            picks = candidates.Take(MaxCars).ToList();
        }

        var dtos = picks.Select(c => AiCarQueryService.MapCar(c)).ToList();
        if (dtos.Count == 0)
        {
            return new AiAssistantResponse
            {
                Message = "Öneri için uygun ilan bulamadım. Önce favorilere araç ekleyebilir veya arama kriteri verebilirsiniz.",
                Intent = nameof(AiAssistantIntent.Recommendation),
                Success = false
            };
        }

        var facts = JsonSerializer.Serialize(new
        {
            intent = "recommendation",
            personalized = !string.IsNullOrWhiteSpace(request.UserId),
            count = dtos.Count,
            cars = dtos
        });
        var text = await _composer.ComposeAsync(message, facts, ct);
        return new AiAssistantResponse
        {
            Message = text,
            Intent = nameof(AiAssistantIntent.Recommendation),
            Cars = dtos,
            FollowUpQuestions = new List<string> { "En ucuz hangisi?", "Güven skoru yüksek olanlar" }
        };
    }

    private async Task<AiAssistantResponse> ListingSummaryAsync(string message, AiAssistantRequest request, AiIntentResult intent, CancellationToken ct)
    {
        var car = await _carQuery.ResolveCarAsync(request.SelectedCarId, intent.CarNameHint, ct);
        if (car is null)
        {
            return new AiAssistantResponse
            {
                Message = "Özet için bir ilan belirtin veya detay sayfasından sorun.",
                Intent = nameof(AiAssistantIntent.ListingSummary),
                Success = false
            };
        }

        var rel = await _reliabilityService.CalculateAsync(car, ct);
        var price = await _priceAnalysisService.AnalyzeAsync(car, null, rel.Score, includeNarrative: true, ct);

        return new AiAssistantResponse
        {
            Message = BuildPriceAnalysisMessage(price),
            Intent = nameof(AiAssistantIntent.ListingSummary),
            Cars = new List<CarAssistantDto> { AiCarQueryService.MapCar(car, rel.Score, price.PredictedPrice) },
            ReliabilityAnalysis = new ReliabilityAnalysisDto
            {
                CarId = car.Id,
                Title = AiCarQueryService.MapCar(car).Title,
                Score = rel.Score,
                Label = rel.TrustLevelTr,
                Summary = rel.UserExplanation
            },
            PriceAnalysis = MapPriceDto(price)
        };
    }

    private static string BuildPriceAnalysisMessage(PriceAnalysisResult a)
    {
        var parts = new List<string> { a.Summary };
        if (a.MlPerspective?.ReferencePrice is > 0)
            parts.Add($"ML perspektifi: {a.MlPerspective.Label} (referans {a.MlPerspective.ReferencePrice:N0} TL).");
        if (a.MarketPerspective?.ReferencePrice is > 0)
            parts.Add($"Piyasa perspektifi: {a.MarketPerspective.Label} (medyan {a.MarketPerspective.ReferencePrice:N0} TL).");
        if (a.LlmAnalysis?.UsedLlm == true)
        {
            if (!string.IsNullOrWhiteSpace(a.LlmAnalysis.FormattedReport))
                parts.Add("LLM uzman analizi kartta gösterildi.");
            else if (!string.IsNullOrWhiteSpace(a.LlmAnalysis.Explanation))
                parts.Add($"LLM değerlendirmesi: {a.LlmAnalysis.Explanation}");
        }
        return string.Join(" ", parts);
    }

    private static PriceAnalysisDto MapPriceDto(PriceAnalysisResult a) => new()
    {
        CarId = a.CarId,
        Title = a.CarTitle,
        ListedPrice = a.ListedPrice,
        ReferencePrice = a.ReferencePrice,
        ReferenceSource = a.ReferenceSource,
        PredictedPrice = a.PredictedPrice,
        MarketMedianPrice = a.MarketMedianPrice,
        SimilarListingCount = a.SimilarListingCount,
        DifferenceAmount = a.DifferenceAmount,
        DifferencePercent = a.DifferencePercent,
        Label = a.PriceLabel,
        LabelSeverity = a.PriceLabelSeverity,
        NegotiationMinPrice = a.NegotiationMinPrice,
        NegotiationMaxPrice = a.NegotiationMaxPrice,
        ConfidenceLevel = a.ConfidenceLevel.ToString(),
        Summary = a.Summary,
        Recommendation = a.Recommendation,
        MlPerspectiveLabel = a.MlPerspective?.Label,
        MlPerspectiveReference = a.MlPerspective?.ReferencePrice,
        MarketPerspectiveLabel = a.MarketPerspective?.Label,
        MarketPerspectiveReference = a.MarketPerspective?.ReferencePrice,
        LlmFormattedReport = a.LlmAnalysis?.FormattedReport,
        LlmExplanation = a.LlmAnalysis?.Explanation,
        LlmPurchaseAdvice = a.LlmAnalysis?.PurchaseAdvice,
        LlmUsed = a.LlmAnalysis?.UsedLlm ?? false,
        RiskFactors = a.RiskFactors.ToList()
    };

    private async Task<AiAssistantResponse> CompletenessAsync(string message, AiAssistantRequest request, AiIntentResult intent, CancellationToken ct)
    {
        var car = await _carQuery.ResolveCarAsync(request.SelectedCarId, intent.CarNameHint, ct);
        if (car is null)
            return new AiAssistantResponse { Message = "Eksik bilgi analizi için bir ilan seçin veya detay sayfasından sorun.", Intent = nameof(AiAssistantIntent.ListingCompletenessAnalysis), Success = false };

        var r = await _completenessService.AnalyzeAsync(car, ct);
        var dto = new ListingCompletenessDto
        {
            CarId = r.CarId,
            CompletenessScore = r.CompletenessScore,
            CompletenessLabel = r.CompletenessLabel,
            Summary = r.Summary,
            MissingCriticalFields = r.MissingCriticalFields.ToList(),
            MissingOptionalFields = r.MissingOptionalFields.ToList(),
            PositiveFields = r.PositiveFields.ToList()
        };
        return new AiAssistantResponse
        {
            Message = r.Summary,
            Intent = nameof(AiAssistantIntent.ListingCompletenessAnalysis),
            ListingCompleteness = dto,
            Cars = new List<CarAssistantDto> { AiCarQueryService.MapCar(car) },
            FollowUpQuestions = new List<string> { "Satıcıya ne sormalıyım?", "Bu aracın fiyatı uygun mu?" }
        };
    }

    private async Task<AiAssistantResponse> SellerQuestionsAsync(string message, AiAssistantRequest request, AiIntentResult intent, CancellationToken ct)
    {
        var car = await _carQuery.ResolveCarAsync(request.SelectedCarId, intent.CarNameHint, ct);
        if (car is null)
            return new AiAssistantResponse { Message = "Satıcı soruları için ilan seçin veya detay sayfasından sorun.", Intent = nameof(AiAssistantIntent.SellerQuestions), Success = false };

        var r = await _sellerQuestionService.GenerateQuestionsAsync(car, ct);
        var dto = new SellerQuestionsDto
        {
            CarId = r.CarId,
            Summary = r.Summary,
            CopyText = r.CopyText,
            Questions = r.Questions.Select(q => new SellerQuestionItemDto
            {
                Question = q.Question,
                Category = q.Category,
                Reason = q.Reason,
                Priority = q.Priority
            }).ToList()
        };
        return new AiAssistantResponse
        {
            Message = $"{r.Summary} {r.Questions.Count} soru kartta listelendi; kopyalayıp satıcıya gönderebilirsiniz.",
            Intent = nameof(AiAssistantIntent.SellerQuestions),
            SellerQuestions = dto,
            Cars = new List<CarAssistantDto> { AiCarQueryService.MapCar(car) }
        };
    }

    private async Task<AiAssistantResponse> DescriptionImproveAsync(string message, AiAssistantRequest request, AiIntentResult intent, CancellationToken ct)
    {
        var car = await _carQuery.ResolveCarAsync(request.SelectedCarId, intent.CarNameHint, ct);
        if (car is null)
            return new AiAssistantResponse { Message = "Açıklama iyileştirme için ilan seçin veya ilan ekleme sayfasındaki asistanı kullanın.", Intent = nameof(AiAssistantIntent.DescriptionImprovement), Success = false };

        var tone = message.Contains("bayi", StringComparison.OrdinalIgnoreCase) ? DescriptionTone.DealerStyle
            : message.Contains("kısa", StringComparison.OrdinalIgnoreCase) ? DescriptionTone.Short
            : DescriptionTone.Professional;

        var result = await _descriptionAssistant.GenerateDescriptionAsync(car.Id, tone, ct);
        var dto = new ImprovedDescriptionDto
        {
            OriginalDescription = result.OriginalDescription,
            ImprovedDescription = result.ImprovedDescription,
            DetectedIssues = result.DetectedIssues.ToList(),
            Warning = result.Warning
        };
        return new AiAssistantResponse
        {
            Message = result.Success ? "İyileştirilmiş açıklama önerisi hazır." : (result.Warning ?? "Açıklama üretilemedi."),
            Intent = nameof(AiAssistantIntent.DescriptionImprovement),
            ImprovedDescription = dto,
            Cars = new List<CarAssistantDto> { AiCarQueryService.MapCar(car) }
        };
    }

    private async Task<AiAssistantResponse> ComparisonAsync(string message, AiAssistantRequest request, CancellationToken ct)
    {
        var ids = request.CompareCarIds?.Where(id => id > 0).Distinct().Take(4).ToList() ?? [];
        if (ids.Count < 2 && request.SelectedCarId is > 0)
            ids = new List<int> { request.SelectedCarId.Value };

        if (ids.Count < 2)
            return new AiAssistantResponse
            {
                Message = "Karşılaştırma için en az 2 araç ekleyin (Karşılaştırma sepeti) veya iki araç ID'si belirtin.",
                Intent = nameof(AiAssistantIntent.CarComparison),
                Success = false,
                FollowUpQuestions = new List<string> { "Araçları keşfet", "Karşılaştırma sayfasına git" }
            };

        var comparison = await _comparisonService.CompareAsync(ids, ct);
        var narrative = await _comparisonNarrative.GenerateNarrativeAsync(comparison, ct);
        var dto = new ComparisonResultDto
        {
            Summary = comparison.Summary,
            Recommendation = comparison.Recommendation,
            LlmNarrative = narrative,
            BestValueCarId = comparison.BestValueCarId,
            Cars = comparison.Cars.Select(c => new CompareCarSummaryDto
            {
                Id = c.Id,
                Title = c.Title,
                ListedPrice = c.ListedPrice,
                OdometerKm = c.OdometerKm,
                ReliabilityScore = c.ReliabilityScore
            }).ToList()
        };
        var msg = !string.IsNullOrWhiteSpace(narrative) ? narrative : $"{comparison.Summary} {comparison.Recommendation}";
        return new AiAssistantResponse
        {
            Message = msg,
            Intent = nameof(AiAssistantIntent.CarComparison),
            ComparisonResult = dto,
            Cars = comparison.Cars.Select(c => new CarAssistantDto
            {
                Id = c.Id,
                Title = c.Title,
                Price = c.ListedPrice,
                City = c.City
            }).ToList()
        };
    }

    private async Task<AiAssistantResponse> GeneralHelpAsync(string message, CancellationToken ct)
    {
        var facts = JsonSerializer.Serialize(new
        {
            intent = "general_help",
            capabilities = new[]
            {
                "İlan listeleme ve arama",
                "Fiyat analizi (ML)",
                "Güvenilirlik skoru",
                "Favorilere göre öneri",
                "İlan özeti"
            }
        });
        var text = await _composer.ComposeAsync(message, facts, ct);
        return new AiAssistantResponse
        {
            Message = text,
            Intent = nameof(AiAssistantIntent.GeneralHelp),
            Suggestions = new List<string>
            {
                "Satılık ilanları göster",
                "Leon ara",
                "Bu aracın fiyatı uygun mu?",
                "Güvenilirlik skoru nedir?"
            }
        };
    }

    private AiAssistantResponse FaqResponse(string message)
    {
        var result = _faqService.Search(message);
        var answer = result.GetType().GetProperty("answer")?.GetValue(result)?.ToString()
            ?? "SSS için ilan detay sayfasına bakabilirsiniz.";
        return new AiAssistantResponse
        {
            Message = answer,
            Intent = nameof(AiAssistantIntent.Faq)
        };
    }

    private static AiAssistantResponse RentalDisabledResponse() => new()
    {
        Message = "Kiralama modülü kapalı. Satılık ilan arayabilir, fiyat ve güvenilirlik analizi alabilirsiniz.",
        Intent = nameof(AiAssistantIntent.RentalDisabled),
        Suggestions = new List<string> { "Satılık ilanları göster", "Bana araç öner" }
    };

    private static List<string> BuildFilterSuggestions(AiIntentResult intent)
    {
        var list = new List<string>();
        if (!string.IsNullOrWhiteSpace(intent.SearchQuery)) list.Add(intent.SearchQuery + " ara");
        if (!string.IsNullOrWhiteSpace(intent.City)) list.Add(intent.City + " ilanları");
        if (intent.MaxPrice.HasValue) list.Add("Bütçeye uygun filtrele");
        return list;
    }

    private static List<string> FollowUpsForCars() =>
        new() { "En ucuz hangisi?", "Güven skoru yüksek olanlar", "Fiyat analizi yap" };
}
