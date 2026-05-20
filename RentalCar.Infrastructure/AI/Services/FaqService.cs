using RentalCar.Application.Abstractions.AI;

namespace RentalCar.AI.Services
{
    public class FaqService : IFaqService
    {
        private static readonly Dictionary<string, string> Faq = new(StringComparer.OrdinalIgnoreCase)
        {
            ["satin"] = "Satin alma akisi icin ilan detayindan Satın Al adimini kullanin; fiyat ve guven skorunu inceleyin.",
            ["guven"] = "Ilan guvenilirligi skoru; aciklama, fiyat, gorsel ve detay zenginligine gore hesaplanir.",
            ["fiyat"] = "Fiyat analizi icin ilan detayindaki Fiyat Zekasi kartina bakin veya asistana ilan numarasi ile sorun.",
            ["ekspertiz"] = "Satin alma oncesi ekspertiz, hasar kaydi ve km tutarliligini dogrulamaniz onerilir.",
            ["iptal"] = "Satin alma talebi durumuna gore iptal kurallari ilan sahibi ve platform politikalarina baglidir.",
            ["sigorta"] = "Arac sigortasi ve tescil islemleri satin alma sonrasi taraflar arasinda netlestirilmelidir."
        };

        public object Search(string question)
        {
            var q = (question ?? string.Empty).ToLowerInvariant();
            if (ContainsAny(q, "kiral", "rent", "rezerv"))
            {
                return new
                {
                    found = true,
                    topic = "rental_disabled",
                    answer = "Kiralama modulu su an desteklenmiyor. Satilik ilan arama, fiyat analizi ve satin alma akisini kullanabilirsiniz."
                };
            }

            var match = Faq.FirstOrDefault(x => q.Contains(x.Key));
            if (!string.IsNullOrWhiteSpace(match.Key))
            {
                return new { found = true, topic = match.Key, answer = match.Value };
            }

            return new
            {
                found = false,
                answer = "Bu konu icin net bir bilgi bulamadim. Ilan detay sayfasini veya musteri hizmetlerini kullanabilirsiniz."
            };
        }

        private static bool ContainsAny(string value, params string[] patterns)
            => patterns.Any(value.Contains);
    }
}
