namespace RentalCar.ImportTool.Benchmark;

internal static class BenchmarkTestCatalog
{
    public static readonly IReadOnlyList<(string Id, string NameTr)> All =
    [
        ("T1", "Tüm ilanları listeleme"),
        ("T2", "Marka + model filtreleme"),
        ("T3", "Fiyat aralığı filtreleme"),
        ("T4", "Şehir + yakıt + vites filtreleme"),
        ("T5", "Tek ilan detay getirme"),
        ("T6", "Benzer ilanları bulma"),
        ("T7", "Favori ekleme"),
        ("T8", "Yorum ekleme"),
        ("T9", "Karşılaştırma (3 ilan getirme)"),
        ("T10", "Admin onay bekleyen ilanlar")
    ];
}
