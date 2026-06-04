using RentalCar.Application.Contracts.Cars.DescriptionAssistant;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface IListingDescriptionAssistantService
{
    Task<ListingDescriptionImproveResult> ImproveDescriptionAsync(ListingDescriptionImproveRequest request, CancellationToken cancellationToken = default);
    Task<ListingDescriptionImproveResult> GenerateDescriptionAsync(int carId, DescriptionTone tone = DescriptionTone.Professional, CancellationToken cancellationToken = default);
    ListingDescriptionImproveResult ValidateDescription(string description);
}
