using RentalCar.Application.Contracts.Cars.SellerQuestions;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface ISellerQuestionService
{
    Task<SellerQuestionResult> GenerateQuestionsAsync(Car car, CancellationToken cancellationToken = default);
}
