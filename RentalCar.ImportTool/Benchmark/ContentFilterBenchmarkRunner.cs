using System.Diagnostics;
using RentalCar.Application.Common.ContentSafety;

namespace RentalCar.ImportTool.Benchmark;

internal static class ContentFilterBenchmarkRunner
{
    private const int Iterations = 10_000;

    public static ContentFilterResult Run()
    {
        var sample = BuildSampleComment500Chars();
        var detected = AbusiveContentFilter.ContainsAbusiveLanguage(sample);

        // Temiz metin ölçümü (500 karakter)
        var cleanTimes = new List<long>();
        for (var i = 0; i < Iterations; i++)
        {
            var sw = Stopwatch.StartNew();
            _ = AbusiveContentFilter.ContainsAbusiveLanguage(sample);
            sw.Stop();
            cleanTimes.Add(sw.ElapsedMilliseconds);
        }

        return new ContentFilterResult
        {
            TextLengthChars = sample.Length,
            Iterations = Iterations,
            AvgMs = cleanTimes.Average(),
            MinMs = cleanTimes.Min(),
            MaxMs = cleanTimes.Max(),
            SampleDetectedAbusive = detected
        };
    }

    /// <summary>500 karakterlik örnek yorum (tez ölçümü için).</summary>
    private static string BuildSampleComment500Chars()
    {
        const string baseText =
            "Aracı geçen hafta gördüm, genel durumu iyi görünüyor. Kilometre ve model yılı ilanla uyumlu. " +
            "Satıcı tramer ve boya konusunda bilgi verdi, ekspertiz randevusu almayı düşünüyorum. " +
            "Fiyat konusunda pazarlık payı olabilir mi acaba? Yakıt tüketimi ve lastik durumu hakkında da " +
            "detay isteyeceğim. Şehir dışından geldiğim için video veya ek fotoğraf paylaşımı çok işime yarar. " +
            "Teşekkürler, dönüş bekliyorum.";
        if (baseText.Length >= 500)
            return baseText[..500];
        return baseText.PadRight(500, '.');
    }
}
