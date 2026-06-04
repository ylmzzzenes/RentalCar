namespace RentalCar.ImportTool.Benchmark;

internal static class BenchmarkStats
{
    public static DatabaseSideMetrics FromSamples(IReadOnlyList<long> samples)
    {
        if (samples.Count == 0)
            return new DatabaseSideMetrics { Note = "Ölçüm yok" };

        var sorted = samples.OrderBy(x => x).ToList();
        return new DatabaseSideMetrics
        {
            AvgMs = sorted.Average(),
            MinMs = sorted.Min(),
            MaxMs = sorted.Max(),
            P95Ms = Percentile(sorted, 0.95),
            OperationCount = sorted.Count,
            ErrorCount = 0
        };
    }

    public static DatabaseSideMetrics Failed(string note) =>
        new() { Note = note, OperationCount = 0, ErrorCount = 1 };

    private static double Percentile(IReadOnlyList<long> sorted, double p)
    {
        if (sorted.Count == 1) return sorted[0];
        var rank = (int)Math.Ceiling(p * sorted.Count) - 1;
        rank = Math.Clamp(rank, 0, sorted.Count - 1);
        return sorted[rank];
    }
}
