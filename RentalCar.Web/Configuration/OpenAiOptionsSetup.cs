using Microsoft.Extensions.Options;

using RentalCar.AI.Configuration;

using RentalCar.Infrastructure.AI;



namespace RentalCar.Web.Configuration;



/// <summary>

/// Merges OpenAI + OpenRouter config. When BaseUrl points to OpenRouter, OpenRouter:ApiKey wins over

/// legacy OpenAI:ApiKey entries (e.g. Groq gsk_* keys in user-secrets).

/// </summary>

public sealed class OpenAiOptionsSetup : IConfigureOptions<OpenAiOptions>

{

    private readonly IConfiguration _configuration;



    public OpenAiOptionsSetup(IConfiguration configuration)

    {

        _configuration = configuration;

    }



    public void Configure(OpenAiOptions options)

    {

        _configuration.GetSection("OpenAI").Bind(options);



        var baseUrl = options.BaseUrl ?? _configuration["OpenAI:BaseUrl"] ?? string.Empty;

        if (OpenAiRequestHeaders.IsOpenRouter(baseUrl))

        {

            options.ApiKey = FirstNonEmpty(

                _configuration["OpenRouter:ApiKey"],

                Environment.GetEnvironmentVariable("OPENROUTER_API_KEY"),

                options.ApiKey);

        }

        else if (string.IsNullOrWhiteSpace(options.ApiKey))

        {

            options.ApiKey = FirstNonEmpty(

                Environment.GetEnvironmentVariable("OPENAI_API_KEY"),

                _configuration["OpenRouter:ApiKey"]);

        }



        if (string.IsNullOrWhiteSpace(options.SiteUrl))

            options.SiteUrl = _configuration["OpenRouter:SiteUrl"] ?? options.SiteUrl;



        if (string.IsNullOrWhiteSpace(options.AppName))

            options.AppName = _configuration["OpenRouter:AppName"] ?? options.AppName;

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


