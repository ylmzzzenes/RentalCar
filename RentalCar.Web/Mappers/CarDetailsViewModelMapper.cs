using RentalCar.Application.Contracts.Cars;
using RentalCar.ViewModels;

namespace RentalCar.Web.Mappers;

public class CarDetailsViewModelMapper : ICarDetailsViewModelMapper
{
    public CarDetailsViewModel Map(CarDetailsPageResult result) =>
        new()
        {
            Car = result.Car,
            Seller = result.Seller,
            SimilarCars = result.SimilarCars,
            ListingInsights = result.ListingInsights,
            RecommendedCars = result.RecommendedCars,
            Comments = result.Comments,
            AverageRating = result.AverageRating,
            RatingCount = result.RatingCount,
            CurrentUserRating = result.CurrentUserRating,
            IsFavorite = result.IsFavorite,
            ReliabilityScore = result.ReliabilityScore,
            ReliabilityLabel = result.ReliabilityLabel,
            ReliabilityTrustLevelTr = result.ReliabilityTrustLevelTr,
            ReliabilityExplanation = result.ReliabilityExplanation,
            ReliabilityFactors = result.ReliabilityFactors,
            PriceInsight = result.PriceInsight,
            PriceAnalysis = result.PriceAnalysis,
            SelectedAnalysisEngine = result.SelectedAnalysisEngine,
            ListingQuality = result.ListingQuality,
            ListingCompleteness = result.ListingCompleteness,
            SellerQuestions = result.SellerQuestions
        };
}
