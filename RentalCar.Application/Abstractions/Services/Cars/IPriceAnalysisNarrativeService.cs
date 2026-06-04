using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Domain.Entities;

namespace RentalCar.Application.Abstractions.Services.Cars;

public interface IPriceAnalysisNarrativeService
{
    /// <summary>ML ve kural tabanlı sonuçları değiştirmeden bağımsız LLM değerlendirmesi üretir.</summary>
    Task<LlmPriceAnalysisSection> AnalyzeLlmAsync(
        Car car,
        PriceAnalysisResult deterministicResult,
        CancellationToken cancellationToken = default);

    string BuildDeterministicSummary(PriceAnalysisResult result);
}
