using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RentalCar.AI.Configuration;
using RentalCar.Application.Abstractions.AI;
using RentalCar.Application.Contracts.AI;
using RentalCar.Infrastructure.AI.Services;

namespace RentalCar.ImportTool;

internal static class LlmBenchmarkCli
{
    public static async Task<int> RunAsync(string[] args)
    {
        var webDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "RentalCar.Web"));
        var settings = Path.Combine(webDir, "appsettings.json");
        var settingsDev = Path.Combine(webDir, "appsettings.Development.json");

        if (!File.Exists(settings))
        {
            Console.Error.WriteLine($"appsettings not found: {settings}");
            return 1;
        }

        var config = new ConfigurationBuilder()
            .AddJsonFile(settings)
            .AddJsonFile(settingsDev, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var maxModels = ParseIntArg(args, "--max") ?? 200;
        var outPath = ParseStringArg(args, "--out")
            ?? Path.Combine(webDir, "llm-benchmark-results.json");

        var services = new ServiceCollection();
        services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Warning));
        services.AddHttpClient();
        services.Configure<OpenAiOptions>(config.GetSection("OpenAI"));
        services.Configure<OpenRouterOptions>(config.GetSection("OpenRouter"));
        services.PostConfigure<OpenAiOptions>(o =>
        {
            if (string.IsNullOrWhiteSpace(o.ApiKey))
                o.ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? "";
        });
        services.PostConfigure<OpenRouterOptions>(o =>
        {
            if (string.IsNullOrWhiteSpace(o.ApiKey))
                o.ApiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ?? "";
            o.MaxFreeModelsPerRun = Math.Max(o.MaxFreeModelsPerRun, maxModels);
        });
        services.AddSingleton<LlmChatCompletionClient>();
        services.AddScoped<IOpenRouterModelsClient, OpenRouterModelsClient>();
        services.AddScoped<ILlmModelBenchmarkService, LlmModelBenchmarkService>();

        await using var provider = services.BuildServiceProvider();
        var benchmark = provider.GetRequiredService<ILlmModelBenchmarkService>();
        var openRouter = provider.GetRequiredService<IOpenRouterModelsClient>();

        if (!openRouter.IsConfigured)
        {
            Console.Error.WriteLine("OpenRouter API key missing. Set OpenRouter:ApiKey or OPENROUTER_API_KEY.");
            return 1;
        }

        var freeList = await benchmark.ListOpenRouterFreeModelsAsync();
        Console.WriteLine($"Free text models on OpenRouter: {freeList.Count}");
        Console.WriteLine($"Running benchmark (max {maxModels} models, 3 scenarios each)…");
        Console.WriteLine();

        var report = await benchmark.RunComparisonAsync(maxModels, cancellationToken: default);

        await File.WriteAllTextAsync(outPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"JSON saved: {outPath}");
        Console.WriteLine();

        PrintReport(report);
        return 0;
    }

    private static void PrintReport(LlmBenchmarkReport report)
    {
        if (!string.IsNullOrWhiteSpace(report.Warning))
            Console.WriteLine($"Warning: {report.Warning}");
        Console.WriteLine();

        var rows = report.Rows.Where(r => !r.IsBaseline || r.SuccessCount > 0).ToList();
        var openRouterRows = rows.Where(r => r.IsFree).ToList();
        var winner = openRouterRows
            .Where(r => r.SuccessCount == r.ScenarioCount && r.ScenarioCount > 0)
            .OrderByDescending(r => r.QualityPercent)
            .ThenBy(r => r.AvgLatencyMs)
            .FirstOrDefault();

        Console.WriteLine("=== RESULTS (sorted by quality %, then latency) ===");
        Console.WriteLine();
        Console.WriteLine($"{"Provider",-12} {"Model",-42} {"Qual%",7} {"Avg ms",8} {"OK",5} {"JSON",5} {"TR",5} {"Srch",5}");
        Console.WriteLine(new string('-', 95));

        foreach (var row in rows.OrderByDescending(r => r.QualityPercent).ThenBy(r => r.AvgLatencyMs))
        {
            var price = row.Scenarios.FirstOrDefault(s => s.ScenarioKey == "price_insight");
            var listing = row.Scenarios.FirstOrDefault(s => s.ScenarioKey == "listing_blurb");
            var search = row.Scenarios.FirstOrDefault(s => s.ScenarioKey == "search_intent");
            var tag = row.IsBaseline ? "[BASE]" : row.IsFree ? "[FREE]" : "";
            Console.WriteLine(
                $"{row.Provider,-12} {(row.ModelId.Length > 40 ? row.ModelId[..37] + "..." : row.ModelId),-42} {row.QualityPercent,6:F1} {row.AvgLatencyMs,8} {row.SuccessCount + "/" + row.ScenarioCount,-5} " +
                $"{Fmt(price),5} {Fmt(listing),5} {Fmt(search),5} {tag}");
        }

        Console.WriteLine();
        if (winner is not null)
        {
            Console.WriteLine("=== RECOMMENDED MODEL (OpenRouter free) ===");
            Console.WriteLine($"  Model ID : {winner.ModelId}");
            Console.WriteLine($"  Name     : {winner.DisplayName}");
            Console.WriteLine($"  Quality  : {winner.QualityPercent}% ({winner.TotalQualityScore}/{winner.MaxTotalQualityScore})");
            Console.WriteLine($"  Latency  : {winner.AvgLatencyMs} ms avg");
            Console.WriteLine();
            Console.WriteLine("To use on OpenRouter, set in appsettings:");
            Console.WriteLine("  OpenAI:BaseUrl = https://openrouter.ai/api/v1");
            Console.WriteLine($"  OpenAI:Model   = {winner.ModelId}");
            Console.WriteLine("  OpenAI:ApiKey  = <your OpenRouter key>");
        }
        else
        {
            Console.WriteLine("No fully successful OpenRouter free model found.");
        }

        var baseline = rows.FirstOrDefault(r => r.IsBaseline);
        if (baseline is not null && winner is not null)
        {
            Console.WriteLine();
            Console.WriteLine("=== vs Groq baseline ===");
            Console.WriteLine($"  Groq {baseline.ModelId}: {baseline.QualityPercent}% @ {baseline.AvgLatencyMs}ms");
            Console.WriteLine($"  Winner:              {winner.QualityPercent}% @ {winner.AvgLatencyMs}ms");
        }
    }

    private static string Fmt(LlmBenchmarkScenarioResult? s) =>
        s?.Success == true ? s.QualityScore.ToString() : "—";

    private static int? ParseIntArg(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals(name, StringComparison.OrdinalIgnoreCase) && int.TryParse(args[i + 1], out var n))
                return n;
        return null;
    }

    private static string? ParseStringArg(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals(name, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        return null;
    }
}
