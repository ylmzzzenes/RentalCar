using RentalCar.AI.Configuration;
using RentalCar.AI.Services;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Infrastructure.AI.Services;
using RentalCar.Infrastructure.AI.Services;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars;
using RentalCar.Application.Services.Cars;
using RentalCar.Infrastructure.Services.Cars;
using System.Net.Http.Headers;

namespace RentalCar.Web.Extensions.ServiceCollectionExtensions;

public static class AiServicesExtensions
{
    public static IServiceCollection AddAiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OpenAiOptions>(configuration.GetSection("OpenAI"));
        services.Configure<OpenRouterOptions>(configuration.GetSection("OpenRouter"));
        services.Configure<PriceAnalysisOptions>(configuration.GetSection("PriceAnalysis"));
        services.PostConfigure<OpenAiOptions>(options =>
        {
            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                options.ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty;
            }
        });
        services.PostConfigure<OpenRouterOptions>(options =>
        {
            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                options.ApiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ?? string.Empty;
            }
        });

        services.AddHttpClient(nameof(OpenRouterModelsClient));
        services.AddHttpClient(nameof(LlmChatCompletionClient));
        services.AddSingleton<LlmChatCompletionClient>();
        services.AddScoped<IOpenRouterModelsClient, OpenRouterModelsClient>();
        services.AddScoped<ILlmModelBenchmarkService, LlmModelBenchmarkService>();

        services.AddHttpClient<IAIService, AIService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(35);
        });

        services.AddScoped<IConversationMemoryService, ConversationMemoryService>();
        services.AddScoped<IIntentClassifier, IntentClassifier>();
        services.AddScoped<IToolLayerService, ToolLayerService>();
        services.AddScoped<IRentalService, RentalService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<IFaqService, FaqService>();
        services.AddScoped<IRuleBasedMarketAnalyzer, RuleBasedMarketAnalyzer>();
        services.AddScoped<IPriceInsightLlmComposer, PriceInsightLlmComposer>();
        services.AddScoped<IMachineLearningPriceEstimator, MachineLearningPriceEstimator>();
        services.AddScoped<ICarPriceInsightService, CarPriceAnalysisOrchestrator>();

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
}
