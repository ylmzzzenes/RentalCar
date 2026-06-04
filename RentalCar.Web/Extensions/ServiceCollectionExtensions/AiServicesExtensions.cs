using RentalCar.AI.Configuration;
using RentalCar.AI.Services;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.Abstractions.AI.Assistant;
using RentalCar.Infrastructure.AI.Assistant;
using RentalCar.Infrastructure.AI.Services;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Services.Cars;
using RentalCar.Infrastructure.Services.Cars;
using RentalCar.Web.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;

namespace RentalCar.Web.Extensions.ServiceCollectionExtensions;

public static class AiServicesExtensions
{
    public static IServiceCollection AddAiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OpenRouterOptions>(configuration.GetSection("OpenRouter"));
        services.AddSingleton<IConfigureOptions<OpenAiOptions>, OpenAiOptionsSetup>();
        services.Configure<OpenRouterOptions>(options =>
        {
            if (string.IsNullOrWhiteSpace(options.ApiKey))
                options.ApiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ?? string.Empty;
        });
        services.Configure<PriceAnalysisOptions>(configuration.GetSection("PriceAnalysis"));

        services.AddHttpClient(nameof(OpenRouterModelsClient));
        services.AddHttpClient(nameof(LlmChatCompletionClient));
        services.AddSingleton<LlmChatCompletionClient>();
        services.AddScoped<IOpenRouterModelsClient, OpenRouterModelsClient>();
        services.AddScoped<ILlmModelBenchmarkService, LlmModelBenchmarkService>();

        services.AddScoped<IAiIntentResolver, AiIntentResolver>();
        services.AddScoped<AiCarQueryService>();
        services.AddScoped<AiAssistantComposer>();
        services.AddScoped<IAiAssistantService, AiAssistantService>();
        services.AddScoped<IAIService, AssistantBackedAiService>();

        services.AddScoped<IConversationMemoryService, ConversationMemoryService>();
        services.AddScoped<IIntentClassifier, IntentClassifier>();
        services.AddScoped<IToolLayerService, ToolLayerService>();
        services.AddScoped<IRentalService, RentalService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<IFaqService, FaqService>();
        services.AddScoped<IRuleBasedMarketAnalyzer, RuleBasedMarketAnalyzer>();
        services.AddScoped<IPriceInsightLlmComposer, PriceInsightLlmComposer>();
        services.AddScoped<IMachineLearningPriceEstimator, MachineLearningPriceEstimator>();
        services.AddScoped<IMarketReferencePriceService, MarketReferencePriceService>();
        services.AddScoped<ICarPriceAnalysisService, CarPriceAnalysisService>();
        services.AddScoped<IEngineScopedPriceAnalysisService, EngineScopedPriceAnalysisService>();
        services.AddScoped<IPriceAnalysisNarrativeService, PriceAnalysisNarrativeService>();
        services.AddScoped<ICarPriceInsightService, CarPriceAnalysisOrchestrator>();
        services.AddScoped<IListingDescriptionAssistantService, ListingDescriptionAssistantService>();
        services.AddScoped<ICarComparisonNarrativeService, CarComparisonNarrativeService>();

        services.AddHttpClient(nameof(CarCatalogImageSyncService));

        var aiBaseUrl = configuration["AiApi:BaseUrl"] ?? "http://localhost:8000";

        services.AddHttpClient<PricingApiClient>(client =>
        {
            client.BaseAddress = new Uri(aiBaseUrl);
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<DescriptionService>(client =>
        {
            client.BaseAddress = new Uri(aiBaseUrl);
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }

    private static string ResolveLlmApiKey(IConfiguration configuration)
    {
        var baseUrl = configuration["OpenAI:BaseUrl"] ?? string.Empty;
        if (baseUrl.Contains("openrouter.ai", StringComparison.OrdinalIgnoreCase))
        {
            return FirstNonEmpty(
                configuration["OpenRouter:ApiKey"],
                Environment.GetEnvironmentVariable("OPENROUTER_API_KEY"),
                configuration["OpenAI:ApiKey"]);
        }

        return FirstNonEmpty(
            configuration["OpenAI:ApiKey"],
            Environment.GetEnvironmentVariable("OPENAI_API_KEY"),
            configuration["OpenRouter:ApiKey"]);
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        }

        return string.Empty;
    }
}
