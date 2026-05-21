namespace RentalCar.Application.Contracts.Cars;

public enum AnalysisEngineType
{
    RuleBased = 0,
    LargeLanguageModel = 1,
    Hybrid = 2,
    MachineLearning = 3
}

public static class AnalysisEngineTypeExtensions
{
    public static AnalysisEngineType ParseOrDefault(string? value, AnalysisEngineType defaultEngine = AnalysisEngineType.Hybrid)
    {
        if (string.IsNullOrWhiteSpace(value))
            return defaultEngine;

        return Enum.TryParse<AnalysisEngineType>(value, ignoreCase: true, out var parsed)
            ? parsed
            : defaultEngine;
    }

    public static string ToDisplayNameTr(this AnalysisEngineType engine) => engine switch
    {
        AnalysisEngineType.RuleBased => "Kural tabanlı piyasa",
        AnalysisEngineType.LargeLanguageModel => "LLM açıklama",
        AnalysisEngineType.Hybrid => "Hibrit (kural + LLM)",
        AnalysisEngineType.MachineLearning => "Makine öğrenmesi",
        _ => engine.ToString()
    };

    public static bool IsMachineLearningAvailable(this AnalysisEngineType engine, bool mlConfigured)
        => engine == AnalysisEngineType.MachineLearning && mlConfigured;
}
