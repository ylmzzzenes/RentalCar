using RentalCar.Application.Contracts.AI;

namespace RentalCar.Application.Abstractions.AI;

public interface ILlmModelBenchmarkService
{
    Task<IReadOnlyList<LlmModelInfo>> ListOpenRouterFreeModelsAsync(CancellationToken cancellationToken = default);
    Task<LlmBenchmarkReport> RunComparisonAsync(
        int? maxFreeModels = null,
        IReadOnlyList<string>? onlyModelIds = null,
        CancellationToken cancellationToken = default);
}
