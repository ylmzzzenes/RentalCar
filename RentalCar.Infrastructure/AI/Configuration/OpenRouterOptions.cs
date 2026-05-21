namespace RentalCar.AI.Configuration;

public sealed class OpenRouterOptions
{
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1";
    public string SiteUrl { get; set; } = "http://localhost:5221";
    public string AppName { get; set; } = "CarSales";
    public int TimeoutSeconds { get; set; } = 60;
    public int MaxFreeModelsPerRun { get; set; } = 40;
    public int DelayBetweenModelsMs { get; set; } = 400;
}
