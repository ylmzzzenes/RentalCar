using RentalCar.Application.Contracts.AI;

namespace RentalCar.ViewModels.Admin;

public sealed class LlmBenchmarkPageViewModel
{
    public bool OpenRouterConfigured { get; init; }
    public bool GroqConfigured { get; init; }
    public string GroqModel { get; init; } = string.Empty;
    public IReadOnlyList<LlmModelInfo> FreeModels { get; init; } = Array.Empty<LlmModelInfo>();
    public LlmBenchmarkReport? LastReport { get; init; }
    public int MaxModelsPerRun { get; init; } = 40;
}
