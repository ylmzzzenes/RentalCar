namespace RentalCar.AI.Configuration
{
    public class OpenAiOptions
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = "nvidia/nemotron-3-nano-omni-30b-a3b-reasoning:free";
        public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1";
        public string SiteUrl { get; set; } = "http://localhost:5221";
        public string AppName { get; set; } = "CarSales";
        public int TimeoutSeconds { get; set; } = 60;
        public int RetryCount { get; set; } = 2;
        public string PromptVersion { get; set; } = "assistant-v2";
    }
}
