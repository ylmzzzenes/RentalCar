using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RentalCar.Infrastructure.Persistence.Context;

namespace RentalCar.ImportTool.Benchmark;

internal static class BenchmarkCli
{
    public static async Task<int> SeedDummyAsync(string[] args)
    {
        var count = args.Length > 1 && int.TryParse(args[1], out var n) ? n : 1000;
        if (count is not (1000 or 5_000 or 10_000 or 50_000))
        {
            Console.WriteLine("Uyarı: Önerilen değerler 1000, 5000, 10000 veya 50000. Devam ediliyor…");
        }

        var (config, db) = await OpenDbAsync(args);
        await using var _ = db;

        var mongoCs = config["Benchmark:MongoConnectionString"]
            ?? Environment.GetEnvironmentVariable("MONGODB_URI")
            ?? "mongodb://localhost:27017";
        var mongo = new MongoBenchmarkStore(mongoCs);

        if (!mongo.IsAvailable)
            Console.WriteLine("MongoDB bağlantısı yok — yalnızca SQL Server doldurulacak.");

        var sql = new SqlBenchmarkStore(db);
        Console.WriteLine($"Benchmark ilanları yükleniyor: {count:N0}…");
        var progress = new Progress<string>(m => Console.WriteLine(m));
        var inserted = await sql.SeedAsync(count, mongo, progress);
        Console.WriteLine($"Tamamlandı: {inserted:N0} ilan (Vin: {BenchmarkConstants.VinPrefix}*)");
        return 0;
    }

    public static async Task<int> RunBenchmarksAsync(string[] args)
    {
        var runAll = args.Length > 0 && args[0].Equals("--benchmark-all", StringComparison.OrdinalIgnoreCase);
        var dbOnly = args.Length > 0 && args[0].Equals("--benchmark-db", StringComparison.OrdinalIgnoreCase);
        var scales = runAll || dbOnly
            ? BenchmarkConstants.Scales
            : new[] { ParseIntArg(args, "--scale") ?? 1000 };

        var (config, db) = await OpenDbAsync(args);
        await using var _ = db;

        var mongoCs = config["Benchmark:MongoConnectionString"]
            ?? Environment.GetEnvironmentVariable("MONGODB_URI")
            ?? "mongodb://localhost:27017";
        var mongo = new MongoBenchmarkStore(mongoCs);

        var report = new BenchmarkReport();
        if (!mongo.IsAvailable)
            report.Notes.Add("MongoDB kullanılamadı; Test 1 yalnızca SQL Server sonuçlarını içerir.");

        var outputDir = string.IsNullOrWhiteSpace(config["Benchmark:OutputDirectory"])
            ? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "RentalCar.Web", "benchmark-output"))
            : config["Benchmark:OutputDirectory"]!;

        foreach (var scale in scales)
        {
            Console.WriteLine();
            Console.WriteLine($"========== Ölçek: {scale:N0} ilan ==========");

            var current = await new SqlBenchmarkStore(db).CountBenchmarkCarsAsync();
            if (current != scale)
            {
                Console.WriteLine($"Mevcut benchmark ilan: {current:N0}. {scale:N0} adede yeniden yükleniyor…");
                var sqlSeed = new SqlBenchmarkStore(db);
                await sqlSeed.SeedAsync(scale, mongo, new Progress<string>(Console.WriteLine));
            }
            else
            {
                Console.WriteLine($"Benchmark ilan sayısı zaten {scale:N0}.");
            }

            Console.WriteLine("Test 1: Veritabanı sorguları…");
            var dbResult = await DatabaseBenchmarkRunner.RunAsync(db, mongo, scale, CancellationToken.None);
            report.Test1_Database.Add(dbResult);
            PrintDbResult(dbResult);
        }

        if (!dbOnly)
        {
            Console.WriteLine();
            Console.WriteLine("Test 2: AI motor gecikmesi…");
            var sql = new SqlBenchmarkStore(db);
            var sampleIds = await sql.GetSampleCarIdsAsync(10);
            report.Test2_AiLatency = await AiLatencyBenchmarkRunner.RunAsync(config, db, sampleIds, CancellationToken.None);
            PrintAiResult(report.Test2_AiLatency);

            Console.WriteLine();
            Console.WriteLine("Test 3: ML model metrikleri…");
            report.Test3_MlMetrics = await MlMetricsCollector.CollectAsync(config, CancellationToken.None);
            PrintMlMetrics(report.Test3_MlMetrics);

            Console.WriteLine();
            Console.WriteLine("Test 4: Küfür filtresi…");
            report.Test4_ContentFilter = ContentFilterBenchmarkRunner.Run();
            PrintFilterResult(report.Test4_ContentFilter);
        }
        else
        {
            report.Notes.Add("Yalnızca veritabanı testleri (--benchmark-db).");
        }

        await BenchmarkReportWriter.WriteAsync(report, outputDir, CancellationToken.None);
        return 0;
    }

    private static Task<(IConfiguration Config, RentalCarContext Db)> OpenDbAsync(string[] args)
    {
        var settings = ResolveSettingsPath(args);
        var config = new ConfigurationBuilder()
            .AddJsonFile(settings, optional: false)
            .AddJsonFile(settings.Replace("appsettings.json", "appsettings.Development.json"), optional: true)
            .AddEnvironmentVariables()
            .Build();

        var cs = config.GetConnectionString("RentalCarDb")
            ?? throw new InvalidOperationException("ConnectionStrings:RentalCarDb tanımsız.");

        var options = new DbContextOptionsBuilder<RentalCarContext>()
            .UseSqlServer(cs)
            .Options;

        var db = new RentalCarContext(options);
        return Task.FromResult<(IConfiguration, RentalCarContext)>((config, db));
    }

    private static string ResolveSettingsPath(string[] args)
    {
        var fromArg = ParseStringArg(args, "--settings");
        if (!string.IsNullOrWhiteSpace(fromArg))
            return fromArg!;

        return Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "RentalCar.Web", "appsettings.json"));
    }

    private static int? ParseIntArg(string[] args, string key)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals(key, StringComparison.OrdinalIgnoreCase) && int.TryParse(args[i + 1], out var n))
                return n;
        return null;
    }

    private static string? ParseStringArg(string[] args, string key)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals(key, StringComparison.OrdinalIgnoreCase))
                return args[i + 1];
        return null;
    }

    private static void PrintDbResult(DatabaseScaleResult r)
    {
        foreach (var t in r.Tests)
            Console.WriteLine($"  {t.TestId}: SQL avg {t.SqlServer.AvgMs:F1} p95 {t.SqlServer.P95Ms:F0} | Mongo {(t.MongoDB is null ? "N/A" : $"{t.MongoDB.AvgMs:F1} p95 {t.MongoDB.P95Ms:F0}")}");
    }

    private static void PrintAiResult(AiLatencyResult t)
    {
        PrintEng(t.RuleBasedMarketAnalyzer);
        PrintEng(t.Groq_Llama33_70B);
        PrintEng(t.OpenRouter_Nemotron_PriceNarrative);
    }

    private static void PrintEng(EngineLatency e)
    {
        if (!string.IsNullOrWhiteSpace(e.Note))
            Console.WriteLine($"  {e.Engine}: {e.Note}");
        else
            Console.WriteLine($"  {e.Engine}: ort {e.AvgSeconds:F3}s (min {e.MinSeconds:F3}, max {e.MaxSeconds:F3}) — {e.SuccessCount}/{e.AttemptCount}");
    }

    private static void PrintMlMetrics(MlMetricsResult m)
    {
        Console.WriteLine($"  Kaynak: {m.Source}");
        Console.WriteLine($"  Model: {m.ModelType ?? "—"} | R²={Fmt(m.R2Score)} | MAE={Fmt(m.MaeTl)} TL | RMSE={Fmt(m.RmseTl)} TL");
        if (!string.IsNullOrWhiteSpace(m.Note))
            Console.WriteLine($"  Not: {m.Note}");
    }

    private static void PrintFilterResult(ContentFilterResult t)
    {
        Console.WriteLine($"  {t.TextLengthChars} karakter × {t.Iterations:N0} iterasyon → ort {t.AvgMs:F4} ms");
    }

    private static string Fmt(double? v) => v.HasValue ? $"{v.Value:F2}" : "N/A";
}
