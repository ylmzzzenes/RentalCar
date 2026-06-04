namespace RentalCar.ImportTool.Benchmark;

internal sealed class BenchmarkReport
{
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public List<DatabaseScaleResult> Test1_Database { get; set; } = new();
    public AiLatencyResult? Test2_AiLatency { get; set; }
    public MlMetricsResult? Test3_MlMetrics { get; set; }
    public ContentFilterResult? Test4_ContentFilter { get; set; }
    public List<string> Notes { get; set; } = new();
}

internal sealed class DatabaseScaleResult
{
    public int ListingCount { get; set; }
    public List<DatabaseTestResult> Tests { get; set; } = new();

    [Obsolete("Use Tests collection (T1–T10).")]
    public QueryTimingMs QueryA_FilteredSearch { get; set; } = new();

    [Obsolete("Use Tests collection (T1–T10).")]
    public QueryTimingMs QueryB_DetailLoad { get; set; } = new();
}

internal sealed class DatabaseTestResult
{
    public string TestId { get; set; } = "";
    public string TestName { get; set; } = "";
    public DatabaseSideMetrics SqlServer { get; set; } = new();
    public DatabaseSideMetrics? MongoDB { get; set; }
}

internal sealed class DatabaseSideMetrics
{
    public double AvgMs { get; set; }
    public double MinMs { get; set; }
    public double MaxMs { get; set; }
    public double P95Ms { get; set; }
    public int OperationCount { get; set; }
    public int ErrorCount { get; set; }
    public string? Note { get; set; }
}

internal sealed class QueryTimingMs
{
    public double SqlServer_AvgMs { get; set; }
    public double SqlServer_MinMs { get; set; }
    public double SqlServer_MaxMs { get; set; }
    public double? MongoDB_AvgMs { get; set; }
    public double? MongoDB_MinMs { get; set; }
    public double? MongoDB_MaxMs { get; set; }
    public int Iterations { get; set; }
}

internal sealed class AiLatencyResult
{
    public int CarSampleCount { get; set; }
    public EngineLatency RuleBasedMarketAnalyzer { get; set; } = new();
    public EngineLatency Groq_Llama33_70B { get; set; } = new();
    public EngineLatency OpenRouter_Nemotron_PriceNarrative { get; set; } = new();
}

internal sealed class EngineLatency
{
    public string Engine { get; set; } = "";
    public double AvgSeconds { get; set; }
    public double MinSeconds { get; set; }
    public double MaxSeconds { get; set; }
    public int SuccessCount { get; set; }
    public int AttemptCount { get; set; }
    public string? Note { get; set; }
}

internal sealed class MlMetricsResult
{
    public string Source { get; set; } = "";
    public double? R2Score { get; set; }
    public double? MaeTl { get; set; }
    public double? RmseTl { get; set; }
    public string? ModelType { get; set; }
    public string? Note { get; set; }
}

internal sealed class ContentFilterResult
{
    public int TextLengthChars { get; set; }
    public int Iterations { get; set; }
    public double AvgMs { get; set; }
    public double MinMs { get; set; }
    public double MaxMs { get; set; }
    public bool SampleDetectedAbusive { get; set; }
}
