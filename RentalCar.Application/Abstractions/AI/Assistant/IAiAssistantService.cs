using RentalCar.Application.Contracts.AI.Assistant;

namespace RentalCar.Application.Abstractions.AI.Assistant;

public interface IAiAssistantService
{
    Task<AiAssistantResponse> HandleAsync(AiAssistantRequest request, CancellationToken cancellationToken = default);
}
