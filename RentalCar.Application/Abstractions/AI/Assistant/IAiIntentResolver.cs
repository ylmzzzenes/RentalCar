using RentalCar.Application.Contracts.AI.Assistant;

namespace RentalCar.Application.Abstractions.AI.Assistant;

public interface IAiIntentResolver
{
    AiIntentResult Resolve(string message, int? selectedCarId);
}
