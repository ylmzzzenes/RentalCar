using System.Text;

using System.Text.Json;



namespace RentalCar.ImportTool.Benchmark;



internal static class BenchmarkReportWriter

{

    public static async Task WriteAsync(BenchmarkReport report, string outputDir, CancellationToken ct)

    {

        Directory.CreateDirectory(outputDir);

        var jsonPath = Path.Combine(outputDir, "benchmark-results.json");

        var mdPath = Path.Combine(outputDir, "benchmark-results.md");

        var dbPath = Path.Combine(outputDir, "database-performance-full.md");



        var json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });

        await File.WriteAllTextAsync(jsonPath, json, ct);

        await File.WriteAllTextAsync(mdPath, BuildMarkdown(report), Encoding.UTF8, ct);

        await File.WriteAllTextAsync(dbPath, BuildDatabasePerformanceMarkdown(report), Encoding.UTF8, ct);



        Console.WriteLine($"Rapor: {jsonPath}");

        Console.WriteLine($"Rapor: {mdPath}");

        Console.WriteLine($"Rapor: {dbPath}");

    }



    private static string BuildDatabasePerformanceMarkdown(BenchmarkReport r)

    {

        var sb = new StringBuilder();

        sb.AppendLine("# Veritabanı Performans Testleri (T1–T10)");

        sb.AppendLine($"**Üretim:** {r.GeneratedAtUtc:yyyy-MM-dd HH:mm:ss} UTC");

        sb.AppendLine($"**İterasyon:** 20 ölçüm + 2 ısınma / test");

        sb.AppendLine();



        sb.AppendLine("| Database | Test | RecordCount | AvgMs | MinMs | MaxMs | P95Ms | OperationCount | ErrorCount |");

        sb.AppendLine("|----------|------|-------------|------:|------:|------:|------:|---------------:|-----------:|");



        foreach (var scale in r.Test1_Database)

        {

            foreach (var t in scale.Tests)

            {

                AppendRow(sb, "SQL Server", t.TestId, t.TestName, scale.ListingCount, t.SqlServer);

                if (t.MongoDB is not null)

                    AppendRow(sb, "MongoDB", t.TestId, t.TestName, scale.ListingCount, t.MongoDB);

                else

                    sb.AppendLine($"| MongoDB | {t.TestId} | {scale.ListingCount:N0} | — | — | — | — | 0 | N/A |");

            }

        }



        if (r.Notes.Count > 0)

        {

            sb.AppendLine();

            sb.AppendLine("## Notlar");

            foreach (var n in r.Notes)

                sb.AppendLine($"- {n}");

        }



        return sb.ToString();

    }



    private static void AppendRow(StringBuilder sb, string db, string testId, string testName, int count, DatabaseSideMetrics m)

    {

        if (!string.IsNullOrWhiteSpace(m.Note))

        {

            sb.AppendLine($"| {db} | {testId} | {count:N0} | — | — | — | — | {m.OperationCount} | {m.ErrorCount} | *{m.Note}* |");

            return;

        }



        sb.AppendLine($"| {db} | {testId} — {testName} | {count:N0} | {m.AvgMs:F2} | {m.MinMs:F0} | {m.MaxMs:F0} | {m.P95Ms:F0} | {m.OperationCount} | {m.ErrorCount} |");

    }



    private static string BuildMarkdown(BenchmarkReport r)

    {

        var sb = new StringBuilder();

        sb.AppendLine("# CarSales Benchmark Raporu");

        sb.AppendLine($"**Üretim:** {r.GeneratedAtUtc:yyyy-MM-dd HH:mm:ss} UTC");

        sb.AppendLine();

        sb.AppendLine("Tam tablo: `database-performance-full.md`");

        sb.AppendLine();



        sb.AppendLine("## Test 1 — Veritabanı (T1–T10)");

        foreach (var row in r.Test1_Database)

        {

            sb.AppendLine($"### {row.ListingCount:N0} ilan");

            sb.AppendLine("| Test | SQL avg | SQL p95 | Mongo avg | Mongo p95 |");

            sb.AppendLine("|---|---:|---:|---:|---:|");

            foreach (var t in row.Tests)

            {

                sb.AppendLine($"| {t.TestId} | {t.SqlServer.AvgMs:F2} | {t.SqlServer.P95Ms:F0} | {Fmt(t.MongoDB?.AvgMs)} | {Fmt(t.MongoDB?.P95Ms)} |");

            }

            sb.AppendLine();

        }



        if (r.Test2_AiLatency is not null)

        {

            var t2 = r.Test2_AiLatency;

            sb.AppendLine("## Test 2 — AI motor gecikmesi");

            AppendEngine(sb, t2.RuleBasedMarketAnalyzer);

            AppendEngine(sb, t2.Groq_Llama33_70B);

            AppendEngine(sb, t2.OpenRouter_Nemotron_PriceNarrative);

            sb.AppendLine();

        }



        if (r.Test3_MlMetrics is not null)

        {

            var t3 = r.Test3_MlMetrics;

            sb.AppendLine("## Test 3 — ML metrikleri");

            sb.AppendLine($"| Model | {t3.ModelType} | R² | {Fmt(t3.R2Score)} |");

            sb.AppendLine();

        }



        if (r.Test4_ContentFilter is not null)

        {

            var t4 = r.Test4_ContentFilter;

            sb.AppendLine($"## Test 4 — Content filter: {t4.AvgMs:F4} ms ort.");

            sb.AppendLine();

        }



        return sb.ToString();

    }



    private static void AppendEngine(StringBuilder sb, EngineLatency e)

    {

        sb.AppendLine($"### {e.Engine}");

        if (!string.IsNullOrWhiteSpace(e.Note))

        {

            sb.AppendLine($"*{e.Note}*");

            return;

        }

        sb.AppendLine($"- Ort: {e.AvgSeconds:F3}s | Başarı: {e.SuccessCount}/{e.AttemptCount}");

    }



    private static string Fmt(double? v) => v.HasValue ? v.Value.ToString("F2") : "N/A";

}


