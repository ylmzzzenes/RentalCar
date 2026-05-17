using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RentalCar.Application.Services.Cars
{
    public class CarDetailsPageService : ICarDetailsPageService
    {
        private readonly ICarInteractionService _carInteractionService;
        private readonly ICarListingReliabilityService _listingReliabilityService;
        private readonly ICarListingInsightService _listingInsightService;

        public CarDetailsPageService(ICarInteractionService carInteractionService, ICarListingReliabilityService listingReliabilityService, ICarListingInsightService listingInsightService)
        {
            _carInteractionService = carInteractionService;
            _listingReliabilityService = listingReliabilityService;
            _listingInsightService = listingInsightService;
        }
        public async Task<CarDetailsPageResult?> BuildAsync(int carId, string? currentUserId, bool isAdmin, CancellationToken cancellationToken = default)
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
            };
        }

        
    }
}
