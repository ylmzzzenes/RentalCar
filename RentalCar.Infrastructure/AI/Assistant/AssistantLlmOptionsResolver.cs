using Microsoft.Extensions.Configuration;

namespace RentalCar.Infrastructure.AI.Assistant;

/// <summary>
/// Groq (Assistant bölümü) ayarlarını çözümler; fiyat analizi LLM ve asistan aynı kaynağı kullanır.
/// </summary>
internal static class AssistantLlmOptionsResolver
{
    public static ResolvedAssistantLlm Resolve(IConfiguration configuration)
    {
        var section = configuration.GetSection("Assistant");
        var baseUrl = section["BaseUrl"] ?? configuration["OpenAI:BaseUrl"] ?? "https://api.groq.com/openai/v1";
        var apiKey = FirstNonEmpty(
            section["ApiKey"],
            configuration["Assistant:ApiKey"],
            configuration["OpenAI:ApiKey"],
            Environment.GetEnvironmentVariable("GROQ_API_KEY"),
            Environment.GetEnvironmentVariable("OPENAI_API_KEY")) ?? string.Empty;

        var model = section["Model"] ?? "llama-3.3-70b-versatile";
        var timeout = int.TryParse(section["TimeoutSeconds"], out var t) ? t : 45;
        var siteUrl = section["SiteUrl"] ?? configuration["OpenRouter:SiteUrl"] ?? "http://localhost:5221";
        var appName = section["AppName"] ?? configuration["OpenRouter:AppName"] ?? "CarSales";

        return new ResolvedAssistantLlm(baseUrl.Trim(), apiKey.Trim(), model.Trim(), timeout, siteUrl, appName);
    }

    public static string ProviderLabel(string baseUrl)
    {
        if (baseUrl.Contains("groq.com", StringComparison.OrdinalIgnoreCase))
            return "Groq";
        if (baseUrl.Contains("openrouter", StringComparison.OrdinalIgnoreCase))
            return "OpenRouter";
        return "Custom";
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var v in values)
            if (!string.IsNullOrWhiteSpace(v))
                return v.Trim();
        return null;
    }
}

internal readonly record struct ResolvedAssistantLlm(
    string BaseUrl,
    string ApiKey,
    string Model,
    int TimeoutSeconds,
    string SiteUrl,
    string AppName);
