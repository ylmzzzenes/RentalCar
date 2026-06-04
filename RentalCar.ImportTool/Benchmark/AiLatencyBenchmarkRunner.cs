using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.AI.Configuration;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Application.Contracts.Cars.PriceAnalysis;
using RentalCar.Application.Services.Cars;
using RentalCar.Domain.Entities;
using RentalCar.Infrastructure.AI;
using RentalCar.Infrastructure.AI.Assistant;
using RentalCar.Infrastructure.AI.Services;
using RentalCar.Infrastructure.Persistence.Context;
using RentalCar.Infrastructure.Services.Cars;

namespace RentalCar.ImportTool.Benchmark;

internal static class AiLatencyBenchmarkRunner
{
    public static async Task<AiLatencyResult> RunAsync(
        IConfiguration config,
        RentalCarContext db,
        IReadOnlyList<int> carIds,
        CancellationToken ct)
    {
        var result = new AiLatencyResult { CarSampleCount = carIds.Count };
        if (carIds.Count == 0)
        {
            result.RuleBasedMarketAnalyzer.Note = "Benchmark ilanı bulunamadı.";
            return result;
        }

        var cars = await db.Cars.AsNoTracking()
            .Where(c => carIds.Contains(c.Id))
            .ToListAsync(ct);

        var allBench = await db.Cars.AsNoTracking()
            .Where(c => c.Vin != null && c.Vin.StartsWith(BenchmarkConstants.VinPrefix))
            .Where(c => c.ListedPrice > 0)
            .Take(500)
            .ToListAsync(ct);

        var ruleAnalyzer = new RuleBasedMarketAnalyzer();
        var ruleTimes = new List<double>();

        foreach (var car in cars)
        {
            var comparables = allBench
                .Where(c => c.Id != car.Id && c.Brand == car.Brand)
                .Take(30)
                .ToList();
            var sw = Stopwatch.StartNew();
            _ = ruleAnalyzer.Analyze(car, comparables);
            sw.Stop();
            ruleTimes.Add(sw.Elapsed.TotalSeconds);
        }

        result.RuleBasedMarketAnalyzer = ToLatency("RuleBasedMarketAnalyzer", ruleTimes);

        // Groq via AiAssistantComposer
        var groqTimes = new List<double>();
        var groqOk = 0;
        try
        {
            await using var provider = BuildAiProvider(config);
            var composer = provider.GetRequiredService<AiAssistantComposer>();
            var groqModel = config["Assistant:Model"] ?? "llama-3.3-70b-versatile";
            var groqKey = config["Assistant:ApiKey"] ?? config["OpenAI:ApiKey"] ?? "";

            foreach (var car in cars.Take(10))
            {
                var facts = $"{{\"carId\":{car.Id},\"brand\":\"{car.Brand}\",\"price\":{car.ListedPrice}}}";
                var sw = Stopwatch.StartNew();
                try
                {
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    cts.CancelAfter(TimeSpan.FromSeconds(60));
                    var text = await composer.ComposeAsync(
                        "Bu ilan fiyatı hakkında tek cümle yorum yap.",
                        facts,
                        cts.Token);
                    sw.Stop();
                    if (!string.IsNullOrWhiteSpace(text))
                        groqOk++;
                    groqTimes.Add(sw.Elapsed.TotalSeconds);
                }
                catch
                {
                    sw.Stop();
                    groqTimes.Add(sw.Elapsed.TotalSeconds);
                }
            }

            result.Groq_Llama33_70B = ToLatency(
                $"Groq ({groqModel})",
                groqTimes,
                groqOk,
                string.IsNullOrWhiteSpace(groqKey) ? "API anahtarı yok" : null);
        }
        catch (Exception ex)
        {
            result.Groq_Llama33_70B = new EngineLatency
            {
                Engine = "Groq (Assistant)",
                Note = ex.Message,
                AttemptCount = cars.Count
            };
        }

        // OpenRouter (OpenAI bölümü) — fiyat anlatısı LLM çağrısı
        var narrTimes = new List<double>();
        var narrOk = 0;
        try
        {
            await using var provider = BuildOpenRouterProvider(config);
            var narrative = provider.GetRequiredService<IPriceAnalysisNarrativeService>();
            var openAiModel = config["OpenAI:Model"] ?? "nemotron";

            foreach (var car in cars.Take(10))
            {
                var comparables = allBench.Where(c => c.Id != car.Id && c.Brand == car.Brand).Take(20).ToList();
                var rule = ruleAnalyzer.Analyze(car, comparables);
                var pa = new PriceAnalysisResult
                {
                    CarId = car.Id,
                    CarTitle = $"{car.Brand} {car.Model}",
                    ListedPrice = car.ListedPrice,
                    ReferencePrice = rule.ReferencePrice,
                    MarketMedianPrice = rule.MarketMedianPrice,
                    SimilarListingCount = rule.ComparableCarsCount,
                    DifferencePercent = rule.DifferencePercent,
                    DifferenceAmount = rule.DifferenceAmount,
                    PriceLabel = rule.PricePositionLabelTr ?? "Belirsiz"
                };

                var sw = Stopwatch.StartNew();
                try
                {
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    cts.CancelAfter(TimeSpan.FromSeconds(90));
                    var llm = await narrative.AnalyzeLlmAsync(car, pa, cts.Token);
                    sw.Stop();
                    if (llm.UsedLlm)
                        narrOk++;
                    narrTimes.Add(sw.Elapsed.TotalSeconds);
                }
                catch
                {
                    sw.Stop();
                    narrTimes.Add(sw.Elapsed.TotalSeconds);
                }
            }

            result.OpenRouter_Nemotron_PriceNarrative = ToLatency(
                $"OpenRouter ({openAiModel}) fiyat anlatısı",
                narrTimes,
                narrOk,
                string.IsNullOrWhiteSpace(config["OpenAI:ApiKey"]) ? "OpenAI:ApiKey yok" : null);
        }
        catch (Exception ex)
        {
            result.OpenRouter_Nemotron_PriceNarrative = new EngineLatency
            {
                Engine = "OpenRouter (PriceAnalysisNarrative)",
                Note = ex.Message
            };
        }

        return result;
    }

    private static ServiceProvider BuildAiProvider(IConfiguration config)
    {
        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddHttpClient();
        services.AddSingleton<IConfiguration>(config);
        services.Configure<OpenAiOptions>(config.GetSection("Assistant"));
        services.PostConfigure<OpenAiOptions>(o =>
        {
            if (string.IsNullOrWhiteSpace(o.ApiKey))
                o.ApiKey = config["OpenAI:ApiKey"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "";
            if (string.IsNullOrWhiteSpace(o.BaseUrl))
                o.BaseUrl = config["Assistant:BaseUrl"] ?? "https://api.groq.com/openai/v1";
            if (string.IsNullOrWhiteSpace(o.Model))
                o.Model = config["Assistant:Model"] ?? "llama-3.3-70b-versatile";
        });
        services.AddSingleton<LlmChatCompletionClient>();
        services.AddSingleton<AiAssistantComposer>();
        return services.BuildServiceProvider();
    }

    private static ServiceProvider BuildOpenRouterProvider(IConfiguration config)
    {
        // PriceAnalysisNarrativeService AssistantLlmOptionsResolver kullanır; benchmark için OpenAI bölümünü Assistant'a kopyala
        var benchConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Assistant:BaseUrl"] = config["OpenAI:BaseUrl"] ?? "https://openrouter.ai/api/v1",
                ["Assistant:ApiKey"] = config["OpenAI:ApiKey"] ?? config["OpenRouter:ApiKey"] ?? "",
                ["Assistant:Model"] = config["OpenAI:Model"] ?? "",
                ["Assistant:TimeoutSeconds"] = config["OpenAI:TimeoutSeconds"] ?? "60",
                ["Assistant:SiteUrl"] = config["OpenAI:SiteUrl"] ?? "http://localhost:5221",
                ["Assistant:AppName"] = config["OpenAI:AppName"] ?? "CarSales"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddHttpClient();
        services.AddSingleton<IConfiguration>(benchConfig);
        services.AddSingleton<LlmChatCompletionClient>();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddSingleton<IPriceAnalysisNarrativeService, PriceAnalysisNarrativeService>();
        return services.BuildServiceProvider();
    }

    private static EngineLatency ToLatency(string name, List<double> seconds, int success = -1, string? note = null)
    {
        if (seconds.Count == 0)
            return new EngineLatency { Engine = name, Note = note ?? "Ölçüm yok" };

        return new EngineLatency
        {
            Engine = name,
            AvgSeconds = seconds.Average(),
            MinSeconds = seconds.Min(),
            MaxSeconds = seconds.Max(),
            SuccessCount = success >= 0 ? success : seconds.Count,
            AttemptCount = seconds.Count,
            Note = note
        };
    }
}
