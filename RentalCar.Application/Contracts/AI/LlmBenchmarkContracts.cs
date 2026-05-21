namespace RentalCar.Application.Contracts.AI;

public sealed class LlmModelInfo
{
    public string Provider { get; init; } = string.Empty;
    public string ModelId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public bool IsFree { get; init; }
    public bool SupportsTools { get; init; }
    public int? ContextLength { get; init; }
}

public sealed class LlmBenchmarkScenarioResult
{
    public string ScenarioKey { get; init; } = string.Empty;
    public string ScenarioTitleTr { get; init; } = string.Empty;
    public bool Success { get; init; }
    public int LatencyMs { get; init; }
    public int QualityScore { get; init; }
    public int MaxQualityScore { get; init; } = 100;
    public string? Error { get; init; }
    public string? ResponsePreview { get; init; }
    public int? PromptTokens { get; init; }
    public int? CompletionTokens { get; init; }
}

public sealed class LlmModelBenchmarkRow
{
    public string Provider { get; init; } = string.Empty;
    public string ModelId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public bool IsBaseline { get; init; }
    public bool IsFree { get; init; }
    public IReadOnlyList<LlmBenchmarkScenarioResult> Scenarios { get; init; } = Array.Empty<LlmBenchmarkScenarioResult>();
    public int TotalQualityScore { get; init; }
    public int MaxTotalQualityScore { get; init; }
    public double QualityPercent => MaxTotalQualityScore > 0 ? Math.Round(100.0 * TotalQualityScore / MaxTotalQualityScore, 1) : 0;
    public int AvgLatencyMs { get; init; }
    public int SuccessCount { get; init; }
    public int ScenarioCount { get; init; }
}

public sealed class LlmBenchmarkReport
{
    public DateTime StartedAtUtc { get; init; }
    public DateTime FinishedAtUtc { get; init; }
    public string BaselineProvider { get; init; } = "Groq";
    public string BaselineModelId { get; init; } = string.Empty;
    public int FreeModelsTested { get; init; }
    public int FreeModelsAvailable { get; init; }
    public IReadOnlyList<LlmModelBenchmarkRow> Rows { get; init; } = Array.Empty<LlmModelBenchmarkRow>();
    public string? Warning { get; init; }
}
