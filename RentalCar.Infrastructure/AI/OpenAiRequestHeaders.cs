using System.Net.Http.Headers;

using RentalCar.AI.Configuration;



namespace RentalCar.Infrastructure.AI;



public static class OpenAiRequestHeaders

{

    public static void Apply(HttpRequestMessage request, OpenAiOptions options)

    {

        var apiKey = options.ApiKey?.Trim();

        if (string.IsNullOrEmpty(apiKey))

            return;



        // Authorization cannot be set via TryAddWithoutValidation on HttpRequestMessage;

        // HttpClient also omits DefaultRequestHeaders.Authorization when SendAsync(HttpRequestMessage) is used.

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);



        if (!IsOpenRouter(options.BaseUrl))

            return;



        if (!string.IsNullOrWhiteSpace(options.SiteUrl))

            request.Headers.TryAddWithoutValidation("HTTP-Referer", options.SiteUrl);

        if (!string.IsNullOrWhiteSpace(options.AppName))

            request.Headers.TryAddWithoutValidation("X-Title", options.AppName);

    }



    public static bool IsOpenRouter(string? baseUrl) =>

        !string.IsNullOrWhiteSpace(baseUrl) &&

        baseUrl.Contains("openrouter.ai", StringComparison.OrdinalIgnoreCase);

}


