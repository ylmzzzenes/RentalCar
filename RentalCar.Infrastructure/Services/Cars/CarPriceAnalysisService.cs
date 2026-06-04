using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Application.Services.Cars;
using RentalCar.Domain.Entities;
using RentalCar.Infrastructure.Persistence.Context;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class CarPriceAnalysisService : ICarPriceAnalysisService
{
    private readonly RentalCarContext _context;
    private readonly IMarketReferencePriceService _marketReference;
    private readonly IMachineLearningPriceEstimator _mlEstimator;
    private readonly IPriceLabelService _priceLabel;
    private readonly INegotiationRangeService _negotiation;
    private readonly IPriceAnalysisNarrativeService _narrative;
    private readonly PriceAnalysisOptions _priceOptions;
    private readonly ILogger<CarPriceAnalysisService> _logger;

    public CarPriceAnalysisService(
        RentalCarContext context,
        IMarketReferencePriceService marketReference,
        IMachineLearningPriceEstimator mlEstimator,
        IPriceLabelService priceLabel,
        INegotiationRangeService negotiation,
        IPriceAnalysisNarrativeService narrative,
        IOptions<PriceAnalysisOptions> priceOptions,
        ILogger<CarPriceAnalysisService> logger)
    {
        _context = context;
        _marketReference = marketReference;
        _mlEstimator = mlEstimator;
        _priceLabel = priceLabel;
        _negotiation = negotiation;
        _narrative = narrative;
        _priceOptions = priceOptions.Value;
        _logger = logger;
    }

    public async Task<PriceAnalysisResult> AnalyzeAsync(PriceAnalysisRequest request, CancellationToken cancellationToken = default)
    {
        var car = await _context.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CarId, cancellationToken);
        if (car is null)
            throw new InvalidOperationException($"Araç bulunamadı: {request.CarId}");

        return await AnalyzeAsync(car, null, request.ReliabilityScore, request.IncludeNarrative, cancellationToken);
    }

    public async Task<PriceAnalysisResult> AnalyzeAsync(
        Car car,
        IReadOnlyList<Car>? preloadedSimilarCars,
        int? reliabilityScore,
        bool includeNarrative = true,
        CancellationToken cancellationToken = default)
    {
        var title = BuildTitle(car);
        var listed = car.ListedPrice is > 0 ? car.ListedPrice : null;

        var market = await _marketReference.BuildAsync(car, cancellationToken);
        if (preloadedSimilarCars is { Count: > 0 })
            market = EnrichFromPreloaded(market, preloadedSimilarCars);

        MachineLearningPriceEstimate? ml = null;
        if (_priceOptions.MachineLearningEnabled)
        {
            try
            {
                using var mlCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                mlCts.CancelAfter(TimeSpan.FromSeconds(12));
                ml = await _mlEstimator.TryEstimateAsync(car, mlCts.Token);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "ML tahmini atlandı CarId={CarId}", car.Id);
            }
        }

        var mlMid = ResolveMlMid(ml, car);
        decimal? mlLow = null;
        decimal? mlHigh = null;
        if (_priceOptions.MachineLearningEnabled && mlMid is > 0)
        {
            var likelyUnadjustedStoredBand = car.PredictedPriceMid is > 0
                && car.PredictedPriceMin == car.PredictedPriceMid
                && car.PredictedPriceMax == car.PredictedPriceMid;
            var applyStaleAdjustment = ml?.IsAvailable == true
                || (ml is not { IsAvailable: true } && likelyUnadjustedStoredBand);

            var band = MlPricePresentation.Apply(
                ml?.IsAvailable == true ? ml.Mid : mlMid,
                ml?.Min ?? car.PredictedPriceMin,
                ml?.Max ?? car.PredictedPriceMax,
                _priceOptions,
                applyStaleDataAdjustment: applyStaleAdjustment);
            mlMid = band.Mid;
            mlLow = band.Low;
            mlHigh = band.High;
        }

        var (referencePrice, referenceSource) = ResolveReferencePrice(mlMid, market);

        var diffAmount = CalcDiffAmount(listed, referencePrice);
        var diffPercent = CalcDiffPercent(listed, referencePrice);
        var label = _priceLabel.Resolve(diffPercent);
        var negotiation = _negotiation.Resolve(listed, referencePrice, label.Label);
        var confidence = ResolveConfidence(market, mlMid.HasValue);
        var risks = BuildRiskFactors(car, listed, referencePrice, diffPercent, market, mlMid, ml);
        var positives = BuildPositiveFactors(car, listed, referencePrice, diffPercent, market, reliabilityScore);
        var sellerQuestions = BuildSellerQuestions(car, risks);

        var mlPerspective = BuildPerspective(listed, mlMid, "ML tahmini");
        var marketPerspective = BuildPerspective(listed, market.MedianPrice ?? market.TrimmedMeanPrice,
            $"Benzer ilan medyanı ({market.SimilarListingCount} ilan)");

        var core = new PriceAnalysisResult
        {
            CarId = car.Id,
            CarTitle = title,
            ListedPrice = listed,
            ReferencePrice = referencePrice,
            ReferenceSource = referenceSource,
            PredictedPrice = mlMid,
            PredictedPriceLow = mlLow ?? ml?.Min ?? car.PredictedPriceMin,
            PredictedPriceHigh = mlHigh ?? ml?.Max ?? car.PredictedPriceMax,
            UsedMachineLearning = mlMid.HasValue && (ml?.IsAvailable == true || car.PredictedPriceMid > 0),
            MarketMedianPrice = market.MedianPrice,
            MarketAveragePrice = market.AveragePrice,
            MarketMinPrice = market.MinPrice,
            MarketMaxPrice = market.MaxPrice,
            SimilarListingCount = market.SimilarListingCount,
            MarketCriteria = market.UsedCriteria,
            MarketRelaxedCriteria = market.RelaxedCriteria,
            DifferenceAmount = diffAmount,
            DifferencePercent = diffPercent,
            PriceLabel = label.Label,
            PriceLabelSeverity = label.Severity,
            PriceLabelExplanation = label.Explanation,
            NegotiationMinPrice = negotiation.MinPrice,
            NegotiationMaxPrice = negotiation.MaxPrice,
            NegotiationGuidance = negotiation.Guidance,
            ConfidenceLevel = confidence.Level,
            ConfidenceExplanation = confidence.Explanation,
            PositiveFactors = positives,
            RiskFactors = risks,
            SellerQuestions = sellerQuestions,
            MlPerspective = mlPerspective,
            MarketPerspective = marketPerspective,
            Summary = string.Empty,
            Recommendation = string.Empty
        };

        core = core with
        {
            Summary = _narrative.BuildDeterministicSummary(core),
            Recommendation = BuildRecommendation(core)
        };

        if (!includeNarrative)
            return core;

        try
        {
            var llm = await _narrative.AnalyzeLlmAsync(car, core, cancellationToken);
            return core with { LlmAnalysis = llm };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LLM fiyat analizi atlandı CarId={CarId}", car.Id);
            return core;
        }
    }

    private PricePerspectiveSnapshot? BuildPerspective(decimal? listed, decimal? reference, string sourceDescription)
    {
        if (reference is not > 0) return null;
        var diffAmount = CalcDiffAmount(listed, reference);
        var diffPercent = CalcDiffPercent(listed, reference);
        var label = _priceLabel.Resolve(diffPercent);
        return new PricePerspectiveSnapshot
        {
            ReferencePrice = reference,
            DifferenceAmount = diffAmount,
            DifferencePercent = diffPercent,
            Label = label.Label,
            Severity = label.Severity,
            SourceDescription = sourceDescription
        };
    }

    private static MarketReferenceResult EnrichFromPreloaded(MarketReferenceResult market, IReadOnlyList<Car> preloaded)
    {
        if (market.SimilarListingCount >= 3) return market;
        var prices = preloaded.Where(c => c.ListedPrice > 0).Select(c => c.ListedPrice!.Value).ToList();
        if (prices.Count == 0) return market;
        var sorted = prices.OrderBy(x => x).ToList();
        var mid = sorted.Count % 2 == 0
            ? (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2m
            : sorted[sorted.Count / 2];
        return market with
        {
            SimilarListingCount = Math.Max(market.SimilarListingCount, prices.Count),
            MedianPrice = mid,
            AveragePrice = prices.Average(),
            MinPrice = sorted.First(),
            MaxPrice = sorted.Last(),
            ReferencePrice = mid,
            IsMarketReferenceWeak = prices.Count < 3,
            UsedCriteria = string.IsNullOrWhiteSpace(market.UsedCriteria) ? "Önceden yüklenmiş benzer ilanlar" : market.UsedCriteria
        };
    }

    private decimal? ResolveMlMid(MachineLearningPriceEstimate? ml, Car car)
    {
        if (!_priceOptions.MachineLearningEnabled)
            return null;

        if (ml?.IsAvailable == true && ml.Mid is > 0) return ml.Mid;
        if (car.PredictedPriceMid is > 0) return car.PredictedPriceMid;
        return null;
    }

    private static (decimal? Price, string Source) ResolveReferencePrice(decimal? mlMid, MarketReferenceResult market)
    {
        var marketMedian = market.MedianPrice ?? market.TrimmedMeanPrice ?? market.ReferencePrice;
        var count = market.SimilarListingCount;
        var marketWeak = count < 3 || market.IsMarketReferenceWeak;

        if (mlMid is > 0 && marketMedian is > 0 && !marketWeak)
        {
            var mlWeight = count >= 10 ? 0.45m : 0.60m;
            var marketWeight = 1m - mlWeight;
            var weighted = Math.Round(mlMid.Value * mlWeight + marketMedian.Value * marketWeight, 0);
            return (weighted, ReferencePriceSources.WeightedMlAndMarket);
        }

        if (marketMedian is > 0 && count >= 3)
            return (marketMedian, ReferencePriceSources.SimilarListingMedian);

        if (mlMid is > 0)
            return (mlMid, ReferencePriceSources.MlPrediction);

        if (marketMedian is > 0)
            return (marketMedian, ReferencePriceSources.SimilarListingMedian);

        return (null, ReferencePriceSources.InsufficientData);
    }

    private static (PriceConfidenceLevel Level, string Explanation) ResolveConfidence(MarketReferenceResult market, bool hasMl)
    {
        var count = market.SimilarListingCount;
        if (count >= 10 && hasMl)
            return (PriceConfidenceLevel.High, "Yeterli benzer ilan ve ML tahmini mevcut; analiz güveni yüksek.");
        if (count >= 3 || hasMl)
            return (PriceConfidenceLevel.Medium, count < 3
                ? "Benzer ilan sayısı sınırlı; ML tahmini ile desteklenmiş orta güven analizi."
                : "Benzer ilan verisi mevcut; orta-yüksek güven analizi.");
        return (PriceConfidenceLevel.Low, "Benzer ilan sayısı düşük olduğu için piyasa referansı sınırlı güvenle hesaplandı.");
    }

    private static decimal? CalcDiffAmount(decimal? listed, decimal? reference)
    {
        if (listed is not > 0 || reference is not > 0) return null;
        return listed.Value - reference.Value;
    }

    private static decimal? CalcDiffPercent(decimal? listed, decimal? reference)
    {
        if (listed is not > 0 || reference is not > 0) return null;
        return Math.Round(((listed.Value - reference.Value) / reference.Value) * 100m, 1);
    }

    private static IReadOnlyList<string> BuildRiskFactors(
        Car car, decimal? listed, decimal? reference, decimal? diffPercent,
        MarketReferenceResult market, decimal? mlMid, MachineLearningPriceEstimate? ml)
    {
        var risks = new List<string>();
        if (reference is null or <= 0)
            risks.Add("Referans fiyat üretilemedi; karar için ekspertiz ve ilan doğrulaması gerekir.");
        if (diffPercent is > 20m)
            risks.Add("Fiyat referans değerin %20 üzerinde; pazarlık önerilir.");
        if (diffPercent is < -20m)
            risks.Add("Fiyat referansın çok altında; ilan doğruluğu ve hasar kaydı mutlaka kontrol edilmeli.");
        if (market.SimilarListingCount < 3)
            risks.Add("Benzer ilan sayısı düşük; piyasa referansı sınırlı güvenle hesaplandı.");
        if (mlMid is > 0 && market.MedianPrice is > 0)
        {
            var gap = Math.Abs(mlMid.Value - market.MedianPrice.Value) / market.MedianPrice.Value * 100m;
            if (gap > 25m)
                risks.Add("ML tahmini ile benzer ilan medyanı belirgin farklı; analiz belirsizlik içeriyor.");
        }
        if (ml?.IsAvailable == false && car.PredictedPriceMid is null or <= 0)
            risks.Add("ML tahmini alınamadı; referans çoğunlukla benzer ilanlara dayanıyor.");
        if (car.HasAccidentRecord == 1)
            risks.Add("Hasar kaydı bildirilmiş; tramer ve ekspertiz şart.");
        if (car.ImageUrls.Count == 0)
            risks.Add("Görsel eksik; ilan güvenilirliği düşük olabilir.");
        if (string.IsNullOrWhiteSpace(car.FullDescription) && string.IsNullOrWhiteSpace(car.ShortDescription))
            risks.Add("Açıklama çok kısa; detay eksikliği risk oluşturur.");
        if (car.OdometerKm is > 250_000)
            risks.Add("Kilometre yüksek; bakım geçmişi sorgulanmalı.");
        if (risks.Count == 0)
            risks.Add("Standart ikinci el riskleri geçerli; ekspertiz önerilir.");
        return risks.Take(6).ToList();
    }

    private static IReadOnlyList<string> BuildPositiveFactors(
        Car car, decimal? listed, decimal? reference, decimal? diffPercent,
        MarketReferenceResult market, int? reliabilityScore)
    {
        var list = new List<string>();
        if (diffPercent is >= -7m and <= 7m && reference is > 0)
            list.Add("Fiyat referans değere yakın.");
        if (diffPercent is <= -10m)
            list.Add("Fiyat referansa göre avantajlı görünüyor.");
        if (car.ModelYear >= DateTime.UtcNow.Year - 5)
            list.Add("Model yılı nispeten yeni.");
        if (car.OdometerKm is > 0 and < 120_000)
            list.Add("Kilometre yaşına göre makul.");
        if (!string.IsNullOrWhiteSpace(car.FullDescription) && car.FullDescription.Length > 120)
            list.Add("Açıklama detaylı.");
        if (car.ImageUrls.Count >= 3)
            list.Add("Yeterli görsel mevcut.");
        if (reliabilityScore is >= 75)
            list.Add("İlan güven skoru yüksek.");
        if (market.SimilarListingCount >= 10)
            list.Add("Yeterli benzer ilan ile piyasa referansı güçlü.");
        return list.Take(5).ToList();
    }

    private static IReadOnlyList<string> BuildSellerQuestions(Car car, IReadOnlyList<string> risks)
    {
        var questions = new List<string>();
        if (car.HasAccidentRecord == 1 || risks.Any(r => r.Contains("hasar", StringComparison.OrdinalIgnoreCase)))
            questions.Add("Tramer kaydı var mı? Tutar nedir?");
        questions.Add("Son bakım ve yağ değişimi ne zaman yapıldı?");
        questions.Add("Ekspertiz raporu mevcut mu?");
        if (car.HasServiceHistory != 1)
            questions.Add("Yetkili servis geçmişi var mı?");
        return questions.Take(3).ToList();
    }

    private static string BuildRecommendation(PriceAnalysisResult r)
    {
        if (r.ReferencePrice is null or <= 0)
            return "Yeterli referans üretilemedi; satın almadan önce ekspertiz ve fiyat doğrulaması yapın.";
        return r.PriceLabelSeverity switch
        {
            "success" => "Verilere göre fiyat avantajlı görünüyor; yine de ekspertiz sonrası karar verin.",
            "danger" => "Referans değere göre pahalı; pazarlık yapılmadan alınması mantıklı görünmüyor.",
            "warning" => "Pazarlık mantıklı olabilir; teklif aralığını dikkate alın.",
            _ => "Referans değere yakın; kondisyon ve kayıt kontrolü ile karar verin."
        };
    }

    private static string BuildTitle(Car car) =>
        $"{car.CatalogBrand ?? car.Brand ?? "Araç"} {car.CatalogModelName ?? car.Model ?? ""}".Trim();

}
