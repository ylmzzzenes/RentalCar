using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Services.Cars;

public class CarDetailsPageService : ICarDetailsPageService
{
    private readonly ICarInteractionService _carInteractionService;
    private readonly ICarListingReliabilityService _listingReliabilityService;
    private readonly ICarListingInsightService _listingInsightService;
    private readonly IEngineScopedPriceAnalysisService _enginePriceAnalysis;
    private readonly ICarListingQualityService _listingQualityService;
    private readonly IListingCompletenessService _listingCompletenessService;
    private readonly ISellerQuestionService _sellerQuestionService;

    public CarDetailsPageService(
        ICarInteractionService carInteractionService,
        ICarListingReliabilityService listingReliabilityService,
        ICarListingInsightService listingInsightService,
        IEngineScopedPriceAnalysisService enginePriceAnalysis,
        ICarListingQualityService listingQualityService,
        IListingCompletenessService listingCompletenessService,
        ISellerQuestionService sellerQuestionService)
    {
        _carInteractionService = carInteractionService;
        _listingReliabilityService = listingReliabilityService;
        _listingInsightService = listingInsightService;
        _enginePriceAnalysis = enginePriceAnalysis;
        _listingQualityService = listingQualityService;
        _listingCompletenessService = listingCompletenessService;
        _sellerQuestionService = sellerQuestionService;
    }

    public async Task<CarDetailsPageResult?> BuildAsync(
        int carId,
        string? currentUserId,
        bool isAdmin,
        AnalysisEngineType analysisEngine = AnalysisEngineType.Hybrid,
        CancellationToken cancellationToken = default)
    {
        var result = await _carInteractionService.GetCarDetailAsync(
            carId,
            currentUserId,
            isAdmin,
            cancellationToken);

        if (result == null)
            return null;

        var reliability = await _listingReliabilityService.CalculateAsync(result.Car, cancellationToken);
        var insights = await _listingInsightService.GetInsightsAsync(carId, currentUserId, cancellationToken);
        var priceBundle = await _enginePriceAnalysis.AnalyzeAsync(
            result.Car,
            result.SimilarCars,
            reliability.Score,
            analysisEngine,
            cancellationToken);

        var priceAnalysis = priceBundle.PriceAnalysis;
        var priceInsight = priceBundle.PriceInsight
            ?? PriceAnalysisLegacyMapper.ToInsight(priceAnalysis, analysisEngine);
        var listingQuality = await _listingQualityService.AnalyzeAsync(result.Car, cancellationToken);
        var listingCompleteness = await _listingCompletenessService.AnalyzeAsync(result.Car, cancellationToken);
        var sellerQuestions = await _sellerQuestionService.GenerateQuestionsAsync(result.Car, cancellationToken);

        return new CarDetailsPageResult
        {
            Car = result.Car,
            Seller = result.Seller,
            SimilarCars = result.SimilarCars,
            RecommendedCars = result.RecommendedCars,
            Comments = result.Comments.Select(x => new CarComment
            {
                Id = x.Id,
                Content = $"{x.UserName}|{x.Content}",
                CreatedOn = x.CreatedOn
            }).ToList(),
            AverageRating = result.AverageRating,
            RatingCount = result.RatingCount,
            CurrentUserRating = result.CurrentUserRating,
            IsFavorite = result.IsFavorite,
            ReliabilityScore = reliability.Score,
            ReliabilityLabel = reliability.Label,
            ReliabilityTrustLevelTr = reliability.TrustLevelTr,
            ReliabilityExplanation = reliability.UserExplanation,
            ReliabilityFactors = isAdmin ? reliability.Factors : null,
            ListingInsights = insights,
            PriceInsight = priceInsight,
            PriceAnalysis = priceAnalysis,
            SelectedAnalysisEngine = analysisEngine,
            ListingQuality = listingQuality,
            ListingCompleteness = listingCompleteness,
            SellerQuestions = sellerQuestions
        };
    }
}
