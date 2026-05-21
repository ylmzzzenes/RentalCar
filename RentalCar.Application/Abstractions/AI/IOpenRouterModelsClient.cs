using RentalCar.Application.Contracts.AI;

namespace RentalCar.Application.Abstractions.AI;

public interface IOpenRouterModelsClient
{
    Task<IReadOnlyList<LlmModelInfo>> ListFreeTextModelsAsync(CancellationToken cancellationToken = default);
    bool IsConfigured { get; }
}
