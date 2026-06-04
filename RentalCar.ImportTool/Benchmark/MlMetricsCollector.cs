using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace RentalCar.ImportTool.Benchmark;

internal static class MlMetricsCollector
{
    public static async Task<MlMetricsResult> CollectAsync(IConfiguration config, CancellationToken ct)
    {
        var result = new MlMetricsResult();

        var metricsPath = ResolveMetricsFilePath();
        if (File.Exists(metricsPath))
        {
            try
            {
                var json = await File.ReadAllTextAsync(metricsPath, ct);
                var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                result.Source = metricsPath;
                result.R2Score = ReadDouble(root, "r2", "r2_score", "R2");
                result.MaeTl = ReadDouble(root, "mae", "MAE");
                result.RmseTl = ReadDouble(root, "rmse", "RMSE");
                result.ModelType = ReadString(root, "model", "model_type", "algorithm");
                if (result.R2Score.HasValue || result.MaeTl.HasValue)
                    return result;
            }
            catch (Exception ex)
            {
                result.Note = $"metrics dosyası okunamadı: {ex.Message}";
            }
        }

        var baseUrl = config["AiApi:BaseUrl"]?.TrimEnd('/');
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            foreach (var endpoint in new[] { "/metrics", "/model/metrics", "/health/metrics" })
            {
                try
                {
                    using var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(15) };
                    var response = await http.GetAsync(endpoint, ct);
                    if (!response.IsSuccessStatusCode) continue;

                    var body = await response.Content.ReadAsStringAsync(ct);
                    var doc = JsonDocument.Parse(body);
                    var root = doc.RootElement;
                    result.Source = $"{baseUrl}{endpoint}";
                    result.R2Score = ReadDouble(root, "r2", "r2_score", "R2", "test_r2");
                    result.MaeTl = ReadDouble(root, "mae", "MAE", "test_mae");
                    result.RmseTl = ReadDouble(root, "rmse", "RMSE", "test_rmse");
                    result.ModelType = ReadString(root, "model", "model_type", "algorithm");
                    if (result.R2Score.HasValue || result.MaeTl.HasValue)
                        return result;
                }
                catch
                {
                    // next endpoint
                }
            }
        }

        result.Source = "bulunamadı";
        result.Note ??=
            "ML metrikleri için benchmark/ml-metrics.json oluşturun veya Python servisinde /metrics endpoint'i ekleyin. " +
            "Örnek: { \"model\": \"XGBoost\", \"r2\": 0.82, \"mae\": 125000, \"rmse\": 180000 }";
        result.ModelType ??= "XGBoost veya Random Forest (varsayılan)";
        return result;
    }

    private static string ResolveMetricsFilePath()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "benchmark", "ml-metrics.json"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "RentalCar.ImportTool", "benchmark", "ml-metrics.json")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "benchmark", "ml-metrics.json"))
        };
        return candidates.FirstOrDefault(File.Exists) ?? candidates[1];
    }

    private static double? ReadDouble(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.Number)
                return el.GetDouble();
        }
        return null;
    }

    private static string? ReadString(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String)
                return el.GetString();
        }
        return null;
    }
}
