using RentalCar.Application.Contracts.Cars.ListingCompleteness;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface IListingCompletenessService
{
    Task<ListingCompletenessResult> AnalyzeAsync(Car car, CancellationToken cancellationToken = default);
    Task<CompleteListingPlan> BuildCompletionPlanAsync(Car car, CancellationToken cancellationToken = default);
    Task<ListingCompletenessResult> ApplyCompletionAsync(Car car, CompleteListingUpdate update, CancellationToken cancellationToken = default);
}
