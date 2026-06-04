using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.Comparison;
using RentalCar.Infrastructure.AI.Assistant;
using RentalCar.Infrastructure.AI.Services;

namespace RentalCar.Infrastructure.Services.Cars;

public sealed class CarComparisonNarrativeService : ICarComparisonNarrativeService
{
    private readonly LlmChatCompletionClient _llm;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CarComparisonNarrativeService> _logger;

    public CarComparisonNarrativeService(
        LlmChatCompletionClient llm,
        IConfiguration configuration,
        ILogger<CarComparisonNarrativeService> logger)
    {
        _llm = llm;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string?> GenerateNarrativeAsync(CarComparisonResult comparison, CancellationToken cancellationToken = default)
    {
        if (comparison.Cars.Count < 2) return null;

        var llmOpts = AssistantLlmOptionsResolver.Resolve(_configuration);
        if (string.IsNullOrWhiteSpace(llmOpts.ApiKey))
            return null;

        var sb = new StringBuilder("Karşılaştırılacak araçlar:\n");
        foreach (var c in comparison.Cars)
        {
            sb.AppendLine($"- {c.Title}: {c.ListedPrice:N0} TL, {c.OdometerKm:N0} km, yıl {c.ModelYear}, güven {c.ReliabilityScore}, ilan skoru {c.CompletenessScore}");
        }

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(20));

            var response = await _llm.CompleteAsync(new LlmChatRequest(
                llmOpts.BaseUrl,
                llmOpts.ApiKey,
                llmOpts.Model,
                new[]
                {
                    ("system", ComparisonNarrativePrompt.SystemPrompt),
                    ("user", sb.ToString())
                },
                Temperature: 0.25,
                SiteUrl: llmOpts.SiteUrl,
                AppName: llmOpts.AppName), 20, cts.Token);

            if (response.Success && !string.IsNullOrWhiteSpace(response.Content))
                return response.Content.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Comparison narrative LLM failed");
        }

        return null;
    }
}

internal static class ComparisonNarrativePrompt
{
    public const string SystemPrompt = """
        Sen CARSales platformunda çalışan araç karşılaştırma asistanısın.
        Verilmeyen bilgiyi uydurma. Kesin satın alma tavsiyesi verme.
        Kısa, net, karar odaklı Türkçe yaz.
        Format:
        1. Genel karşılaştırma özeti
        2. En güçlü seçenek
        3. Fiyat/performans öne çıkan
        4. Dikkat edilmesi gereken risk
        5. Son karar önerisi (temkinli)
        """;
}
