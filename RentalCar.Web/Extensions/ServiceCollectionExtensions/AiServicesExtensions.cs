using RentalCar.AI.Configuration;
using RentalCar.AI.Services;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Infrastructure.AI.Services;
using RentalCar.Infrastructure.Services.Cars;
using System.Net.Http.Headers;

namespace RentalCar.Web.Extensions.ServiceCollectionExtensions;

public static class AiServicesExtensions
{
    public static IServiceCollection AddAiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<OpenAiOptions>(configuration.GetSection("OpenAI"));
        services.PostConfigure<OpenAiOptions>(options =>
        {
            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                options.ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty;
            }
        });

        services.AddHttpClient<IAIService, AIService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(35);
        });

        services.AddScoped<IConversationMemoryService, ConversationMemoryService>();
        services.AddScoped<IIntentClassifier, IntentClassifier>();
        services.AddScoped<IToolLayerService, ToolLayerService>();
        services.AddScoped<IRentalService, RentalService>();
        services.AddScoped<IRecommendationService, RecommendationService>();
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<IFaqService, FaqService>();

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
