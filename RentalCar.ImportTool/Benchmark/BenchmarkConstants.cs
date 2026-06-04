namespace RentalCar.ImportTool.Benchmark;

internal static class BenchmarkConstants
{
    public const string VinPrefix = "BENCH-";
    public const string MongoDatabase = "RentalCarBenchmark";
    public const string MongoCollection = "cars";

    public static readonly string[] Brands = ["Volkswagen", "Renault", "Ford", "Toyota", "BMW", "Hyundai", "Opel", "Fiat", "Honda", "Peugeot"];
    public static readonly string[] Models = ["Passat", "Clio", "Focus", "Corolla", "320i", "i20", "Astra", "Egea", "Civic", "308"];
    public static readonly string[] Cities = ["Istanbul", "Ankara", "Izmir", "Bursa", "Antalya", "Adana", "Konya", "Gaziantep", "Karabuk", "Trabzon"];

    public const string BenchmarkUserId = "bench-perf-user-0001";
    public const string BenchmarkUserEmail = "bench.perf@carsales.local";

    public static readonly int[] Scales = [1_000, 5_000, 10_000, 50_000];
}
