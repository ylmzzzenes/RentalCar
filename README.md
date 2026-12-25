# CarSales (RentalCar)

Türkiye odaklı **ikinci el araç ilan** platformu. Fiyat analizi, ilan güvenilirliği, AI asistan, karşılaştırma ve yönetici moderasyonu tek bir ASP.NET Core uygulamasında birleştirilir.

## Mimari

| Katman | Proje | Sorumluluk |
|--------|--------|------------|
| Sunum | `RentalCar.Web` | MVC, API uçları, statik dosyalar |
| Uygulama | `RentalCar.Application` | İş kuralları, sözleşmeler, validasyon |
| Altyapı | `RentalCar.Infrastructure` | EF Core (SQL Server), AI/LLM, MongoDB benchmark |
| Domain | `RentalCar.Domain` | Varlıklar, enum’lar |
| Çekirdek | `RentalCar.Core` | Ortak sonuç tipleri, aspect’ler |
| Araç | `RentalCar.ImportTool` | Excel içe aktarma, performans benchmark |

```
Web → Application → Infrastructure → Domain
         ↑ Autofac (Application modülü)
```

## Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server veya **LocalDB** (`(localdb)\MSSQLLocalDB`)
- (İsteğe bağlı) MongoDB — yalnızca `--benchmark-db` için
- (İsteğe bağlı) Python ML servisi — `AiApi:BaseUrl` (fiyat tahmini API)

## Hızlı başlangıç

```powershell
git clone <repo-url>
cd RentalCar-1

# Geliştirme ayarları (API anahtarları buraya)
copy RentalCar.Web\appsettings.Development.example.json RentalCar.Web\appsettings.Development.json
# Dosyayı düzenleyin: Groq, OpenRouter, e-posta

dotnet ef database update --project RentalCar.Infrastructure --startup-project RentalCar.Web
dotnet run --project RentalCar.Web
```

Tarayıcı: **http://localhost:5221**

İlk çalıştırmada `IdentitySeedData` kullanıcı ve örnek vitrin ilanlarını oluşturur.

Admin kullanıcısının oluşması için önce bir şifre belirleyin:

```powershell
dotnet user-secrets set "AdminSeed:Password" "<şifre>" --project RentalCar.Web
```

## Yapılandırma

| Bölüm | Açıklama |
|--------|----------|
| `ConnectionStrings:RentalCarDb` | SQL Server |
| `Assistant` | Groq — AI asistan, fiyat anlatısı |
| `OpenAI` / `OpenRouter` | OpenRouter — ilan içgörüsü, admin LLM benchmark |
| `AiApi` | Harici ML fiyat API (`/predict`) |
| `PriceAnalysis` | `Hybrid` / `RuleBased` / `LargeLanguageModel` |
| `Benchmark:MongoConnectionString` | DB benchmark için MongoDB |

**Güvenlik:** Gerçek API anahtarlarını repoya koymayın. `appsettings.Development.json` `.gitignore` içindedir; örnek şablon: `appsettings.Development.example.json`.

## Ana özellikler

- **İlanlar:** listeleme, filtre, detay, favori, yorum, puan
- **Araç ekle / düzenle:** zengin form, açıklama asistanı (Kısa / Profesyonel / Bayi)
- **AI fiyat analizi:** kural + benzer ilan + LLM (hibrit)
- **Güvenilirlik / ilan tamlığı:** skor ve satıcıya sorulacak sorular
- **Karşılaştırma:** en fazla 4 araç, AI özet
- **AI asistan:** doğal dil arama ve ilan tavsiyesi
- **Admin:** kullanıcı, ilan onayı, yorum/puan, LLM karşılaştırma ekranı
- **İçerik güvenliği:** küfür/hakaret filtresi (sohbet, yorum, satın alma notu)

## ImportTool

Excel’den demo ilan aktarımı (**mevcut ilanları siler**):

```powershell
dotnet run --project RentalCar.ImportTool -- "C:\yol\ilanlar.xlsx"
```

Benchmark (geliştirici):

```powershell
dotnet run --project RentalCar.ImportTool -- --benchmark-db
dotnet run --project RentalCar.ImportTool -- --benchmark
dotnet run --project RentalCar.ImportTool -- --llm-benchmark
```

## Dokümantasyon

Tez / analiz raporları: [`docs/reports/`](docs/reports/)

## Proje yapısı (özet)

```
RentalCar-1/
├── RentalCar.Web/           # UI + controllers
├── RentalCar.Application/
├── RentalCar.Infrastructure/
├── RentalCar.Domain/
├── RentalCar.Core/
├── RentalCar.ImportTool/
├── docs/reports/            # Veri seti & DB performans raporları
└── README.md
```

## Lisans

Bu depo eğitim / bitirme projesi kapsamındadır. Ticari kullanım için ayrı değerlendirme gerekir.
