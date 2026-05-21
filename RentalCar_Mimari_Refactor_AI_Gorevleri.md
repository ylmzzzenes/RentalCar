# RentalCar Mimari Refactor ve AI Hazırlık Görev Dosyası

Bu dosya Cursor’a görev olarak verilecek şekilde hazırlanmıştır. Amaç, RentalCar projesinde mimariyi temizlemek, controller sorumluluklarını azaltmak, servis sınırlarını netleştirmek ve ileride AI özelliklerini temiz şekilde ekleyebilmektir.

---

## Genel Kurallar

Her görevin başına şunu ekle:

```text
Bu projede mimari refactor yapıyoruz. Amaç davranışı bozmadan controller’ları inceltmek, sorumlulukları servis katmanlarına ayırmak ve AI entegrasyonuna temiz zemin hazırlamak.

Kurallar:
- Gereksiz büyük refactor yapma.
- Mevcut çalışan davranışı bozma.
- Sadece verilen göreve odaklan.
- Her görev sonunda dotnet build çalıştır.
- Build hatası varsa değişikliği tamamlanmış sayma.
- Gerekli namespace ve using hatalarını düzelt.
- Kullanılmayan dependency, field ve using’leri temizle.
- Davranışı değiştirmeden sadece mimariyi sadeleştir.
- Her görev sonunda kısa özet ver.
- Manuel test checklist’i ver.
- Conventional commit mesajı öner.
```

---

## Hedef Mimari Mantığı

```text
Controller = HTTP isteğini alır, servisi çağırır, View döndürür.
Service = iş akışını hazırlar.
Mapper = request/result/viewmodel dönüşümünü yapar.
ViewModel = sadece Web katmanına aittir.
Application = Web ViewModel bilmez.
```

---

## Tamamlanan İşlerin Özeti

```text
1. CarController üçe bölündü:
   - CarBrowseController
   - CarManagementController
   - CarInteractionController

2. View klasörleri ayrıldı:
   - Views/CarBrowse
   - Views/CarManagement
   - Views/CarInteraction

3. Image upload controller’dan çıkarıldı:
   - ICarImageStorageService
   - LocalCarImageStorageService

4. CreateCarCommand mapping controller’dan çıkarıldı:
   - ICreateCarCommandMapper
   - CreateCarCommandMapper

5. Details action sadeleştirildi:
   - GetCarDetailAsync logic service’e taşındı.
   - Reliability hesaplama service’e taşındı.
   - Listing insight service’e taşındı.

6. List action refactor başladı:
   - Başlangıç araç çekme mantığı CarListPageService’e taşındı.
   - Filtreleme CarListFilterService’e taşındı.
   - CarListFilterRequest içine HasFilterCriteria() ve ToCriteriaSummary() eklendi.
   - Recommendation mantığı CarListRecommendationService’e taşındı.

7. List action refactor tamamlandı (Görev 1–4):
   - Reliability batch hesaplama CarListReliabilityService’e taşındı.
   - Reliability dönüş tipi IReadOnlyDictionary<int, ListingReliabilityResult> olarak netleştirildi.
   - ViewBag yerine CarListViewModel kullanılıyor.
   - CarListPageService tüm liste sayfası verisini orchestrate ediyor.
   - CarBrowseController List action sadeleştirildi (ICarListPageService + ICarDetailsPageService).

8. Route/view audit ve dokümantasyon (Görev 13–17):
   - `Home/List` → `CarBrowse/List` redirect; kırık `Views/Car/List` referansı kaldırıldı.
   - `Views/Car` klasörü yok; tüm view’lar CarBrowse/CarManagement altında.
   - `docs/MIMARI_REFACTOR_FILE_REPORT.md`, `LISTING_RELIABILITY_ENGINE_SPLIT_PLAN.md`, `CAR_APP_SERVICE_CREATE_FLOW_AUDIT.md`, `REGRESSION_TESTS.md` eklendi.

9. Controller ve startup refactor (Görev 5–12):
   - CarBrowseController: ICarDetailsPageService, ICarListPageService, ICarDetailsViewModelMapper.
   - CarManagementController: ICarRead/WriteService, kullanılmayan IWebHostEnvironment kaldırıldı.
   - CarInteractionController: yalnızca ICarInteractionService, redirect’ler doğrulandı.
   - Program.cs servis kayıtları extension method’lara taşındı.
   - ICarReadService / ICarWriteService açıldı; CarServices implement ediyor.
   - CarDetailsViewModelMapper eklendi.

10. AI özellikleri (AI Görev 1–6):
   - CarPriceInsightService Application katmanında; Web kopyası kaldırıldı.
   - Details: Fiyat zekâsı + ilan kalitesi kartları; create sonrası TempData özeti.
   - Chat tool: `analyze_car_price` (ToolLayerService).
```

---

# Mimari Refactor Görevleri (Arşiv)

> **Durum:** Görev 1–17 ve **AI Görev 1–6** tamamlandı. Aşağıdaki prompt’lar referans içindir.

## Sonraki faz (önerilen)

`docs/MIMARI_REFACTOR_FILE_REPORT.md` öncelikleri:

1. **ListingReliabilityEngine** parçalama — `docs/LISTING_RELIABILITY_ENGINE_SPLIT_PLAN.md`
2. **CarInteractionService** read path ayrımı
3. **AdminController** → Application servisleri

Son regresyon: `docs/REGRESSION_TESTS.md` (build + liste/detay smoke testleri işlendi).

---

## Görev 1 — List Reliability Hesaplamasını Controller’dan Çıkar

### Amaç

`CarBrowseController.List` içinde kalan reliability batch hesaplamasını ayrı servise almak.

### Cursor Prompt

```text
RentalCar projesinde CarBrowseController içindeki List action refactor’una devam et.

Şu ana kadar:
- CarListPageService başlangıç araç listesini hazırlıyor.
- CarListFilterService filtreleri uyguluyor.
- CarListFilterRequest içinde HasFilterCriteria() ve ToCriteriaSummary() var.
- CarListRecommendationService öneri araçlarını hazırlıyor.
- Testler geçti.

Şimdi List action içindeki reliability batch hesaplamasını controller’dan çıkarmak istiyorum.

Yapılacaklar:

1. RentalCar.Web/Services/Cars klasörü altında ICarListReliabilityService.cs oluştur.

Interface şunu içersin:

Task<object?> CalculateAsync(
    IReadOnlyList<Car> cars,
    CancellationToken cancellationToken = default);

2. RentalCar.Web/Services/Cars klasörü altında CarListReliabilityService.cs oluştur.

Bu servis constructor’da ICarListingReliabilityService alsın.

3. CalculateAsync metodu:
- cars null veya boşsa uygun boş değer dönsün.
- doluysa _listingReliabilityService.CalculateBatchAsync(cars, cancellationToken) çağırsın.
- sonucu dönsün.

4. Program.cs içine DI kaydı ekle:
builder.Services.AddScoped<ICarListReliabilityService, CarListReliabilityService>();

5. CarBrowseController constructor’ına ICarListReliabilityService ekle.

6. CarBrowseController.List action içinde doğrudan _listingReliabilityService.CalculateBatchAsync çağrısını kaldır.

Yerine şunu kullan:

var reliability = await _carListReliabilityService.CalculateAsync(list, cancellationToken);
ViewBag.ReliabilityScores = reliability;

7. Eğer CarBrowseController içinde _listingReliabilityService artık hiçbir yerde kullanılmıyorsa constructor’dan ve field’dan kaldır.

8. Kod derlenebilir olsun. Namespace ve using hatalarını düzelt.

9. dotnet build çalıştır.

10. Sonunda şu formatta rapor ver:
- Yapılan değişiklikler
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Liste açılıyor mu?
- Araç kartlarında güven skoru görünüyor mu?
- Filtreler çalışıyor mu?
- Öneriler çalışıyor mu?
```

### Commit Mesajı

```text
refactor(cars): move list reliability calculation to service
```

---

## Görev 2 — object? Reliability Tipini Gerçek Tipe Çevir

### Amaç

Görev 1’de geçici kullanılan `object?` dönüş tipini gerçek tipe çevirmek.

### Cursor Prompt

```text
RentalCar projesinde CarListReliabilityService içinde geçici olarak object? dönüş tipi kullanıldı. Bunu temizlemek istiyorum.

Yapılacaklar:

1. ICarListingReliabilityService.CalculateBatchAsync metodunun gerçek dönüş tipini bul.

2. ICarListReliabilityService.CalculateAsync metodunun dönüş tipini object? yerine gerçek tipe çevir.

3. CarListReliabilityService içindeki dönüş tipini aynı tipe güncelle.

4. CarBrowseController.List içinde reliability değişkeninin kullanımını yeni tipe göre düzelt.

5. ViewBag.ReliabilityScores ataması çalışmaya devam etsin.

6. Gereksiz using ve nullable uyarılarını temizle.

7. dotnet build çalıştır.

8. Sonunda şu formatta rapor ver:
- Hangi gerçek tipe geçildi?
- Yapılan değişiklikler
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Liste açılıyor mu?
- Reliability skorları hâlâ görünüyor mu?
- View tarafında runtime hata yok mu?
```

### Commit Mesajı

```text
refactor(cars): use typed list reliability result
```

---

## Görev 3 — ViewBag Yerine CarListViewModel Oluştur

### Amaç

`List` action içinde çok sayıda `ViewBag` var. Typed ViewModel’e geçilecek.

### Cursor Prompt

```text
RentalCar projesinde CarBrowseController.List action içinde ViewBag kullanımı fazla. Bunu typed view model ile temizlemek istiyorum.

Yapılacaklar:

1. RentalCar.Web/ViewModels klasörü altında CarListViewModel.cs oluştur.

Bu model şu alanları içersin:
- List<Car> Cars
- List<Car> RecommendedCars
- reliability scores için mevcut gerçek tip neyse o tipte ReliabilityScores
- string? Brand
- string? Model
- string? Renk
- string? City
- string? YakitTuru
- string? Vites
- string? BodyType
- int? Yil
- int? MinYil
- int? MaxYil
- int? MinKm
- int? MaxKm
- decimal? MinFiyat
- decimal? MaxFiyat
- string? SearchString
- string? PostedBy

2. CarBrowseController.List içinde ViewBag.Brand, ViewBag.Model, ViewBag.Renk, ViewBag.City, ViewBag.YakitTuru, ViewBag.Vites, ViewBag.BodyType, ViewBag.Yil, ViewBag.MinYil, ViewBag.MaxYil, ViewBag.MinKm, ViewBag.MaxKm, ViewBag.MinFiyat, ViewBag.MaxFiyat, ViewBag.SearchString, ViewBag.PostedBy, ViewBag.ReliabilityScores, ViewBag.RecommendedCars atamalarını kaldır.

3. Bunların yerine CarListViewModel oluştur.

4. return View(list) yerine return View(viewModel) yap.

5. Views/CarBrowse/List.cshtml dosyasının model tipini List<Car> yerine CarListViewModel olarak güncelle.

6. View içinde eski Model kullanımı listeyi temsil ediyorsa Model.Cars olarak düzelt.

7. View içinde ViewBag.RecommendedCars yerine Model.RecommendedCars kullan.

8. View içinde ViewBag.ReliabilityScores yerine Model.ReliabilityScores kullan.

9. View içinde filtre input value’ları ViewBag yerine Model alanlarından beslensin.

10. Davranışı değiştirme. Sadece ViewBag kullanımını typed ViewModel’e taşı.

11. dotnet build çalıştır.

12. Sonunda şu formatta rapor ver:
- Yapılan değişiklikler
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Liste açılıyor mu?
- Filtre değerleri formda korunuyor mu?
- Öneriler görünüyor mu?
- Reliability skorları görünüyor mu?
- Marka/model/fiyat/km filtreleri çalışıyor mu?
```

### Commit Mesajı

```text
refactor(cars): replace list ViewBag data with view model
```

---

## Görev 4 — List Action için Tek Page Result Üret

### Amaç

`List` action’ın birden çok servisi tek tek çağırması yerine, `CarListPageService` tüm liste sayfası sonucunu hazırlasın.

### Cursor Prompt

```text
RentalCar projesinde CarBrowseController.List action artık birçok küçük servisi çağırıyor. Controller’ı daha da inceltmek istiyorum.

Mevcut servisler:
- ICarListPageService
- ICarListFilterService
- ICarListRecommendationService
- ICarListReliabilityService

Amaç:
CarBrowseController.List action içinde bu servislerin tek tek çağrılması yerine, CarListPageService veya yeni bir CarListPageComposer tüm liste sayfası sonucunu hazırlasın.

Yapılacaklar:

1. Eğer mevcut CarListPageService Web katmanındaysa, onu liste sayfası orchestration servisi olarak genişlet.

2. BuildAsync metodunun parametrelerini şu şekilde düzenle:
Task<CarListViewModel> BuildAsync(
    CarListFilterRequest filter,
    bool isAdmin,
    CancellationToken cancellationToken = default);

3. BuildAsync içinde:
- başlangıç araç listesini al
- filtreleri ICarListFilterService ile uygula
- criteriaSummary = filter.ToCriteriaSummary()
- hasFilterCriteria = filter.HasFilterCriteria()
- recommendation servisinden recommended cars al
- reliability servisinden reliability scores al
- CarListViewModel oluşturup dön

4. CarBrowseController.List action içinde:
- sadece CarListFilterRequest oluşturulsun
- isAdmin alınsın
- _carListPageService.BuildAsync(filter, isAdmin, cancellationToken) çağrılsın
- return View(viewModel) yapılsın

5. Controller içinde artık doğrudan:
- _carsServices
- _carListFilterService
- _carListRecommendationService
- _carListReliabilityService
çağrıları kalmasın.

6. Gerekirse constructor’dan kullanılmayan bağımlılıkları kaldır.

7. Davranış değişmesin.

8. dotnet build çalıştır.

9. Sonunda şu formatta rapor ver:
- Yapılan değişiklikler
- Controller’dan kaldırılan bağımlılıklar
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Liste açılıyor mu?
- Tüm filtreler çalışıyor mu?
- Öneriler çalışıyor mu?
- Reliability çalışıyor mu?
- Admin/non-admin görünürlük doğru mu?
```

### Commit Mesajı

```text
refactor(cars): compose list page data in service
```

---

## Görev 5 — CarBrowseController Bağımlılıklarını Temizle

### Cursor Prompt

```text
RentalCar projesinde CarBrowseController refactor sonrası kullanılmayan dependency ve field’ları temizlemek istiyorum.

Yapılacaklar:

1. CarBrowseController içindeki tüm private readonly field’ları kontrol et.

2. Constructor parametrelerini kontrol et.

3. Action’larda kullanılmayan bağımlılıkları kaldır.

4. Özellikle şunlar artık kullanılmıyorsa kaldır:
- CarServices
- ICarInteractionService
- ICarListingReliabilityService
- ICarListingInsightService
- ICarListFilterService
- ICarListRecommendationService
- ICarListReliabilityService

5. Controller’da sadece gerçekten kullanılan servisler kalsın.

6. Gereksiz using’leri temizle.

7. dotnet build çalıştır.

8. Sonunda şu formatta rapor ver:
- Kaldırılan bağımlılıklar
- Kalan bağımlılıklar
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- List çalışıyor mu?
- Details çalışıyor mu?
- Get çalışıyor mu?
```

### Commit Mesajı

```text
refactor(cars): remove unused browse controller dependencies
```

---

## Görev 6 — CarManagementController Bağımlılıklarını Temizle

### Cursor Prompt

```text
RentalCar projesinde CarManagementController refactor sonrası kullanılmayan dependency ve field’ları temizlemek istiyorum.

Yapılacaklar:

1. CarManagementController içindeki private readonly field’ları kontrol et.

2. Constructor parametrelerini kontrol et.

3. Action’larda kullanılmayan bağımlılıkları kaldır.

4. Özellikle şunları kontrol et:
- IWebHostEnvironment artık kullanılmamalı.
- ICarImageStorageService kullanılmalı.
- ICreateCarCommandMapper kullanılmalı.
- ICarAppService kullanılmalı.
- CarServices gerçekten kullanılıyor mu kontrol et.
- ICarListingReliabilityService create sonrası TempData için kullanılıyorsa kalsın.

5. Gereksiz using’leri temizle.

6. dotnet build çalıştır.

7. Create/Edit/Delete akışlarını manuel test et.

8. Sonunda şu formatta rapor ver:
- Kaldırılan bağımlılıklar
- Kalan bağımlılıklar
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Create formu açılıyor mu?
- Resimli create çalışıyor mu?
- Edit çalışıyor mu?
- Delete çalışıyor mu?
```

### Commit Mesajı

```text
refactor(cars): remove unused management controller dependencies
```

---

## Görev 7 — CarInteractionController Bağımlılık ve Redirect Kontrolü

### Cursor Prompt

```text
RentalCar projesinde CarInteractionController refactor sonrası kontrol yapmak istiyorum.

Yapılacaklar:

1. CarInteractionController içinde sadece kullanıcı etkileşim action’ları kalsın:
- ToggleFavorite
- Rate
- AddComment

2. Controller sadece gerçekten gereken servisleri alsın.
Genelde sadece ICarInteractionService yeterli olmalı.

3. RedirectToAction çağrılarını kontrol et.
Details sayfasına dönen redirect’ler şu şekilde açık olmalı:
RedirectToAction("Details", "CarBrowse", new { id = carId });

4. Authorize/AllowAnonymous attribute’larını kontrol et.
Favori, puan ve yorum için authenticated user gerekiyorsa [Authorize] kullan.

5. Gereksiz using’leri temizle.

6. dotnet build çalıştır.

7. Favori, puan, yorum işlemlerini manuel test et.

8. Sonunda şu formatta rapor ver:
- Yapılan değişiklikler
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Favori çalışıyor mu?
- Puan çalışıyor mu?
- Yorum çalışıyor mu?
- İşlem sonrası detay sayfasına dönüyor mu?
```

### Commit Mesajı

```text
refactor(cars): clean interaction controller flow
```

---

## Görev 8 — Program.cs Servis Kayıtlarını Modülerleştir

### Cursor Prompt

```text
RentalCar projesinde Program.cs içindeki servis kayıtlarını modülerleştirmek istiyorum.

Amaç:
Program.cs sadece üst seviye bootstrap akışını göstermeli. Servis kayıtları extension method’lara taşınmalı.

Yapılacaklar:

1. RentalCar.Web/Extensions/ServiceCollectionExtensions klasörü oluştur.

2. Şu extension dosyalarını oluştur:
- ApplicationServicesExtensions.cs
- InfrastructureServicesExtensions.cs
- AiServicesExtensions.cs
- WebServicesExtensions.cs
- AuthServicesExtensions.cs

3. Program.cs içindeki servis kayıtlarını mantıklı şekilde bu extension method’lara taşı.

Örnek:
- MVC, session, cache, web-level mapper/service kayıtları → AddWebServices
- AI servisleri, AI HttpClient kayıtları → AddAiServices
- DbContext, repository, infrastructure servisleri → AddInfrastructureServices
- Identity/cookie/auth ayarları → AddAuthServices
- Application service kayıtları → AddApplicationServices

4. Program.cs içinde bu methodlar zincirleme veya ayrı ayrı çağrılsın.

5. Davranış değişmesin. Sadece registration organizasyonu değişsin.

6. Duplicate registration varsa not al ama davranışı bozacak şekilde silme. Emin olduğun tekrarları temizleyebilirsin.

7. dotnet build çalıştır.

8. Uygulamayı açıp login, liste, detay, create akışlarını test et.

9. Sonunda şu formatta rapor ver:
- Hangi kayıtlar hangi extension’a taşındı?
- Silinen duplicate registration var mı?
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Uygulama açılıyor mu?
- Login/register çalışıyor mu?
- Liste/detay çalışıyor mu?
- Create çalışıyor mu?
- AI/chat endpointleri hata veriyor mu?
```

### Commit Mesajı

```text
refactor(startup): organize service registrations
```

---

## Görev 9 — CarServices Concrete Bağımlılığına Interface Aç

### Cursor Prompt

```text
RentalCar projesinde CarServices concrete bağımlılığını azaltmak istiyorum.

Amaç:
CarServices doğrudan controller veya web orchestration servislerine inject edilmesin. Önce read/write ayrımı için interface açalım.

Yapılacaklar:

1. CarServices sınıfındaki public metotları incele.

2. Okuma metotları için ICarReadService interface’i oluştur.
Örnek:
- GetAllAsync
- GetByIdAsync
- benzer read/query metotları

3. Yazma metotları için ICarWriteService interface’i oluştur.
Örnek:
- CreateAsync
- UpdateAsync
- DeleteAsync

4. CarServices sınıfı bu interface’leri implement etsin.

5. DI kaydında:
builder.Services.AddScoped<ICarReadService, CarServices>();
builder.Services.AddScoped<ICarWriteService, CarServices>();
şeklinde kayıt yap.

Eğer mevcut CarServices kaydı gerekiyorsa geçiş sürecinde kaldırma, ama yeni yerlerde interface kullan.

6. CarBrowseController, CarManagementController ve Web.Services.Cars altındaki servislerde doğrudan CarServices kullanımı varsa mümkün olduğunca ICarReadService / ICarWriteService ile değiştir.

7. Davranış değişmesin.

8. dotnet build çalıştır.

9. Liste, detay, create, edit, delete akışlarını test et.

10. Sonunda şu formatta rapor ver:
- Açılan interface’ler
- Hangi sınıflar interface’e geçirildi?
- Hâlâ CarServices concrete kullanan yerler var mı?
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Liste çalışıyor mu?
- Detay çalışıyor mu?
- Create/Edit/Delete çalışıyor mu?
```

### Commit Mesajı

```text
refactor(cars): introduce read and write service abstractions
```

---

## Görev 10 — CarDetailsPageService Konumunu ve Bağımlılıklarını Kontrol Et

### Cursor Prompt

```text
RentalCar projesinde CarDetailsPageService mimari konumunu ve bağımlılıklarını kontrol etmek istiyorum.

Amaç:
Application katmanı Web ViewModel bilmemeli. CarDetailsPageService eğer Application katmanındaysa Web ViewModel kullanmamalı, sadece Application Contracts/Cars altındaki CarDetailsPageResult dönmeli.

Yapılacaklar:

1. CarDetailsPageService hangi katmanda bulunuyor kontrol et.

2. Eğer Application katmanındaysa:
- Web namespace’inden hiçbir şey kullanmadığından emin ol.
- CarDetailsViewModel kullanmamalı.
- CarDetailsPageResult dönmeli.

3. ICarDetailsPageService dönüş tipi CarDetailsPageResult? olmalı.

4. CarBrowseController Details action içinde CarDetailsPageResult, Web katmanındaki CarDetailsViewModel’e map edilsin.

5. Eğer Web namespace’i Application içine sızmışsa temizle.

6. dotnet build çalıştır.

7. Detay sayfasını manuel test et:
- reliability
- insight
- comments/rating/favorite
- similar/recommended cars

8. Sonunda şu formatta rapor ver:
- Katman ihlali bulundu mu?
- Düzeltilen namespace/using var mı?
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Details çalışıyor mu?
- Insight/reliability görünür mü?
```

### Commit Mesajı

```text
refactor(cars): enforce details page service boundaries
```

---

## Görev 11 — CarDetailsViewModel Mapping’i Web Mapper’a Taşı

### Cursor Prompt

```text
RentalCar projesinde CarBrowseController.Details action içindeki CarDetailsPageResult -> CarDetailsViewModel mapping kodunu controller’dan çıkarmak istiyorum.

Yapılacaklar:

1. RentalCar.Web/Mappers klasörü altında ICarDetailsViewModelMapper.cs oluştur.

Metot:
CarDetailsViewModel Map(CarDetailsPageResult result);

2. RentalCar.Web/Mappers klasörü altında CarDetailsViewModelMapper.cs oluştur.

3. Mevcut Details action içindeki CarDetailsViewModel oluşturma kodunu bu mapper’a taşı.

4. Program.cs içine DI kaydı ekle:
builder.Services.AddScoped<ICarDetailsViewModelMapper, CarDetailsViewModelMapper>();

5. CarBrowseController constructor’ına ICarDetailsViewModelMapper ekle.

6. Details action içinde:
var model = _carDetailsViewModelMapper.Map(result);
return View(model);
şeklinde kullan.

7. Davranış değişmesin.

8. dotnet build çalıştır.

9. Detay sayfasını test et.

10. Sonunda şu formatta rapor ver:
- Yapılan değişiklikler
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Details açılıyor mu?
- Reliability, insight, comments geliyor mu?
```

### Commit Mesajı

```text
refactor(cars): move details view model mapping to mapper
```

---

## Görev 12 — CarListViewModel Mapping / Composition Kontrolü

### Cursor Prompt

```text
RentalCar projesinde CarBrowseController.List action’ın final sadeleşmesini yapmak istiyorum.

Hedef:
List action sadece:
- CarListFilterRequest oluşturmalı
- isAdmin almalı
- _carListPageService.BuildAsync(filter, isAdmin, cancellationToken) çağırmalı
- return View(viewModel) yapmalı

Yapılacaklar:

1. CarBrowseController.List action içindeki kalan tüm business/page composition mantığını kontrol et.

2. Şunlar controller içinde kalmamalı:
- araç verisi çekme
- filtre uygulama
- criteria summary üretme
- recommendation hesaplama
- reliability hesaplama
- ViewBag doldurma

3. Bunların hepsi CarListPageService içinde veya ilgili alt servislerde olmalı.

4. Controller’da sadece action parametrelerinden CarListFilterRequest oluşturma kalsın.

5. Kullanılmayan dependency ve using’leri temizle.

6. dotnet build çalıştır.

7. Liste sayfasını ve tüm filtreleri test et.

8. Sonunda şu formatta rapor ver:
- List action final hali kaç satır civarında?
- Controller’dan kaldırılan sorumluluklar
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Liste açılıyor mu?
- Tüm filtreler çalışıyor mu?
- Öneriler çalışıyor mu?
- Reliability görünüyor mu?
```

### Commit Mesajı

```text
refactor(cars): simplify list action orchestration
```

---

## Görev 13 — Route ve View Klasörü Audit’i Yap

### Cursor Prompt

```text
RentalCar projesinde controller ve view klasörleri bölündü. Route ve view referanslarını audit etmek istiyorum.

Yapılacaklar:

1. Tüm solution’da aşağıdakileri ara:
- asp-controller="Car"
- RedirectToAction(nameof(
- RedirectToAction("Details"
- RedirectToAction("List"
- Url.Action(
- /Car/
- Views/Car/

2. Eski CarController’a referans kalmışsa doğru yeni controller’a yönlendir:
- List, Details, Get -> CarBrowse
- Index, Create, Edit, Delete, DeleteConfirm -> CarManagement
- ToggleFavorite, Rate, AddComment -> CarInteraction

3. View klasörlerini kontrol et:
- Views/CarBrowse/List.cshtml
- Views/CarBrowse/Details.cshtml
- Views/CarManagement/Index.cshtml
- Views/CarManagement/Edit.cshtml
- Views/CarManagement/Delete.cshtml

4. Eski Views/Car klasörü boşsa veya gereksizse kaldır. İçinde partial varsa Shared’a taşı veya ilgili klasöre al.

5. dotnet build çalıştır.

6. Manuel route testleri öner:
- /CarBrowse/List
- /CarBrowse/Details/{id}
- /CarManagement/Index
- edit/delete linkleri
- favorite/rate/comment postları

7. Sonunda şu formatta rapor ver:
- Eski Car referansı kaldı mı?
- Taşınan view/partial var mı?
- Build sonucu
- Manuel test checklist’i
- Önerilen commit mesajı
```

### Test Checklist

```text
- Tüm linkler doğru controller’a gidiyor mu?
- 404 var mı?
- Form postları çalışıyor mu?
```

### Commit Mesajı

```text
refactor(routes): align car routes with split controllers
```

---

## Görev 14 — Büyük Dosya ve Sorumluluk Raporu Üret

### Cursor Prompt

```text
RentalCar projesinde mimari refactor sonrası kalan büyük dosya ve sorumluluk risklerini analiz et.

Kod değiştirme. Sadece rapor üret.

Şunları incele:
- Controllers
- Services/Cars
- Application/Services/Cars
- Infrastructure/AI
- Program.cs
- ListingReliabilityEngine.cs
- AIService.cs varsa
- CarAppService.cs

Rapor formatı:
1. Dosya adı
2. Yaklaşık sorumluluğu
3. Sorun var mı?
4. Bölünmeli mi?
5. Önerilen yeni sınıflar
6. Risk seviyesi: düşük / orta / yüksek
7. Refactor önerisi

Kodda değişiklik yapma.
Sonunda 5 maddelik öncelik listesi çıkar.
```

### Commit Mesajı

```text
Commit yok. Bu görev sadece rapor üretir.
```

---

## Görev 15 — ListingReliabilityEngine için Parçalama Planı Çıkar

### Cursor Prompt

```text
RentalCar projesinde ListingReliabilityEngine.cs dosyasını incele.

Kod değiştirme. Sadece parçalama planı çıkar.

Şunları belirle:
1. İçinde hangi skor kategorileri var?
2. Hangi private metotlar hangi skor kategorisine ait?
3. Description, Price, Seller, Image, Duplicate, DetailRichness, Consistency gibi ayrı scorer sınıflarına bölünebilir mi?
4. Önerilen interface ne olmalı?
5. Engine finalde sadece scorer’ları compose eden sınıf haline nasıl gelir?
6. Bu refactor için güvenli adım sırası ne olmalı?
7. Her adım için test önerisi ne olmalı?

Rapor sonunda önerilen commit serisini de ver.
Kod değiştirme.
```

### Commit Mesajı

```text
Commit yok. Bu görev sadece plan üretir.
```

---

## Görev 16 — CarAppService Create Flow Audit’i Yap

### Cursor Prompt

```text
RentalCar projesinde CarAppService.cs dosyasını incele.

Kod değiştirme. Sadece create flow mimari raporu çıkar.

Şunları analiz et:
1. CarAppService şu anda hangi işleri yapıyor?
2. Create flow içinde mapping, validation, business rule, AI enrichment, fallback pricing, entity hazırlama var mı?
3. Hangi private metotlar ayrı servise çıkmalı?
4. ICarAiEnrichmentService doğru yerde mi?
5. Rental fallback pricing ayrı servis olmalı mı?
6. Create flow için önerilen nihai yapı ne olmalı?

Rapor formatı:
- Mevcut görev
- Sorun
- Önerilen ayrım
- Risk
- Refactor sırası
- Önerilen commit mesajları

Kod değiştirme.
```

### Commit Mesajı

```text
Commit yok. Bu görev sadece plan üretir.
```

---

## Görev 17 — Regression Test Checklist Dokümanı Oluştur

### Cursor Prompt

```text
RentalCar projesi için refactor sonrası regression test checklist dokümanı oluşturmak istiyorum.

Kod davranışını değiştirme.

docs/REGRESSION_TESTS.md oluştur.

İçerik şu bölümleri kapsasın:

1. Listeleme testleri
- liste açılır
- marka filtresi
- model filtresi
- arama
- fiyat aralığı
- km aralığı
- yakıt/vites/kasa
- admin olmayan sadece onaylı görür
- admin onaysızları da görür

2. Detay testleri
- detay açılır
- reliability görünür
- insight görünür
- comments/rating/favorite görünür
- similar/recommended görünür

3. Interaction testleri
- favori ekle/çıkar
- puan ver
- yorum ekle
- işlem sonrası detay sayfasına dön

4. Management testleri
- create form açılır
- resimsiz create
- resimli create
- upload klasörüne dosya düşer
- edit
- delete

5. Auth/Admin testleri
- anonymous list
- user list
- admin list
- admin onaylı/onaysız farkı

6. AI testleri için placeholder
- price insight
- listing quality
- chat tool
- recommendation

Sonunda test sonuç tablosu formatı ekle:
Test | Sonuç | Detay

Commit mesajı öner.
```

### Commit Mesajı

```text
docs(testing): add regression checklist
```

---

# AI Özellikleri için Görev Taslağı

---

## AI Görev 1 — CarPriceInsightResult Oluştur

```text
RentalCar projesine AI Price Intelligence özelliği eklemek için ilk adımı at.

Amaç:
Araç detay sayfasında yapılandırılmış fiyat analizi göstermek.

Yapılacaklar:
1. RentalCar.Application/Contracts/Cars altında CarPriceInsightResult.cs oluştur.
2. Alanlar:
- decimal? ListedPrice
- decimal? PredictedMinPrice
- decimal? PredictedMidPrice
- decimal? PredictedMaxPrice
- decimal? SuggestedPrice
- decimal? MarketAveragePrice
- decimal? MarketMedianPrice
- decimal? DifferenceAmount
- decimal? DifferencePercent
- string PricePositionLabel
- string PricePositionLabelTr
- int ConfidenceScore
- int ComparableCarsCount
- string Summary
- string Explanation
- IReadOnlyList<string> PositiveFactors
- IReadOnlyList<string> NegativeFactors
- IReadOnlyList<string> ComparableCarNotes
3. dotnet build çalıştır.
4. Commit mesajı öner.
```

Commit:

```text
feat(ai): add car price insight result contract
```

---

## AI Görev 2 — ICarPriceInsightService Oluştur

```text
RentalCar projesinde fiyat zekâsı analizi için servis kontratı oluştur.

Yapılacaklar:
1. RentalCar.Application/Abstractions/Cars altında ICarPriceInsightService.cs oluştur.
2. Metot:
Task<CarPriceInsightResult> AnalyzeAsync(
    Car car,
    IReadOnlyList<Car> comparableCars,
    CancellationToken cancellationToken = default);
3. Application katmanı Web bağımlılığı içermemeli.
4. dotnet build çalıştır.
5. Commit mesajı öner.
```

Commit:

```text
feat(ai): add car price insight service abstraction
```

---

## AI Görev 3 — CarPriceInsightService Implementasyonu

```text
RentalCar projesinde ICarPriceInsightService implementasyonu oluştur.

Yapılacaklar:
1. RentalCar.Application/Services/Cars altında CarPriceInsightService.cs oluştur.
2. Car entity’de fiyat alanı olarak ListedPrice kullan.
3. Kilometre alanı OdometerKm, yıl alanı ModelYear olacak.
4. predicted alanlar:
- PredictedPriceMin
- PredictedPriceMid
- PredictedPriceMax
5. Benzer araçlardan market average ve median hesapla.
6. Benchmark önceliği:
- PredictedPriceMid
- MarketMedian
- MarketAverage
- ListedPrice
7. DifferenceAmount ve DifferencePercent hesapla.
8. Etiketler:
- <= -10%: Underpriced / Piyasanın altında
- >= 10%: Overpriced / Piyasanın üstünde
- diğer: Fair / Dengeli
9. ConfidenceScore üret.
10. PositiveFactors, NegativeFactors, ComparableCarNotes üret.
11. dotnet build çalıştır.
12. Commit mesajı öner.
```

Commit:

```text
feat(ai): implement car price insight analysis
```

---

## AI Görev 4 — Details Sayfasına PriceInsight Bağla

```text
RentalCar projesinde CarPriceInsightService sonucunu detay sayfasına bağla.

Yapılacaklar:
1. CarDetailsPageResult içine CarPriceInsightResult? PriceInsight ekle.
2. CarDetailsViewModel içine CarPriceInsightResult? PriceInsight ekle.
3. CarDetailsPageService içinde ICarPriceInsightService inject et.
4. SimilarCars veya uygun comparableCars listesini kullanarak AnalyzeAsync çağır.
5. Result içine PriceInsight koy.
6. CarDetailsViewModelMapper varsa mapping’e ekle.
7. Details.cshtml içinde Fiyat Zekâsı kartı oluştur.
8. Kartta:
- ListedPrice
- PredictedMin/Mid/Max
- SuggestedPrice
- DifferencePercent
- PricePositionLabelTr
- ConfidenceScore
- PositiveFactors
- NegativeFactors
göster.
9. dotnet build çalıştır.
10. Detay sayfasını test et.
11. Commit mesajı öner.
```

Commit:

```text
feat(ai): show price insight on car details
```

---

## AI Görev 5 — Listing Quality Analyzer

```text
RentalCar projesine ilan kalite analizi özelliği ekle.

Amaç:
İlanın başlık, açıklama, fiyat, görsel ve veri zenginliği açısından kalite skorunu hesaplamak.

Yapılacaklar:
1. CarListingQualityResult contract oluştur.
2. ICarListingQualityService abstraction oluştur.
3. CarListingQualityService implementasyonu oluştur.
4. Skor alanları:
- OverallScore
- TitleScore
- DescriptionScore
- PriceScore
- ImageScore
- DetailRichnessScore
- QualityLabel
- QualityLabelTr
- Suggestions
5. Detay sayfasında kalite kartı göster.
6. Create sonrası TempData ile kalite özeti gösterilebilir.
7. dotnet build çalıştır.
8. Commit mesajı öner.
```

Commit:

```text
feat(ai): add listing quality analyzer
```

---

## AI Görev 6 — Chat Tool Entegrasyonu

```text
RentalCar projesinde chat tarafına fiyat analizi tool desteği ekle.

Amaç:
Kullanıcı chat üzerinden “bu araç pahalı mı?” dediğinde CarPriceInsightService çağrılabilsin.

Yapılacaklar:
1. ToolLayerService veya ilgili AI tool servisinde price insight tool tanımı ekle.
2. Tool carId parametresi alsın.
3. ICarPriceInsightService kullanarak analiz üretsin.
4. Chat response içinde doğal dil özet dönsün.
5. Hata/fallback durumlarını yönet.
6. dotnet build çalıştır.
7. Chat endpoint test checklist’i ver.
8. Commit mesajı öner.
```

Commit:

```text
feat(ai): expose price insight as chat tool
```

---

# Final Regression Test Tablosu

Her büyük görevden sonra şu tabloyu doldur:

```text
Test | Sonuç | Detay
Build | Geçti | 0 hata (May 2026)
Liste sayfası | Geçti | /CarBrowse/List 200
Detay + Fiyat zekâsı | Geçti | Details 200, kartlar görünür
Detay + İlan kalitesi | Geçti | Details 200
Home/List redirect | Geçti | 302 → CarBrowse/List
Marka filtresi | Geçti/Kaldı | ...
Model filtresi | Geçti/Kaldı | ...
Arama kutusu | Geçti/Kaldı | ...
Fiyat aralığı | Geçti/Kaldı | ...
Km aralığı | Geçti/Kaldı | ...
Yakıt/Vites/Kasa | Geçti/Kaldı | ...
Admin olmayan → sadece onaylı | Geçti/Kaldı | ...
Detay sayfası | Geçti/Kaldı | ...
Reliability | Geçti/Kaldı | ...
Insight | Geçti/Kaldı | ...
Favori | Geçti/Kaldı | ...
Puan | Geçti/Kaldı | ...
Yorum | Geçti/Kaldı | ...
Create form | Geçti/Kaldı | ...
Resimli create | Geçti/Kaldı | ...
Upload klasörü | Geçti/Kaldı | ...
Edit | Geçti/Kaldı | ...
Delete | Geçti/Kaldı | ...
```

---

# Commit Mesajı Kuralları

Conventional commit kullan:

```text
feat     → yeni özellik
fix      → hata düzeltme
refactor → davranış değişmeden kod düzenleme
docs     → dokümantasyon
test     → test ekleme/düzeltme
chore    → config/package/altyapı
style    → formatlama
perf     → performans
```

Örnekler:

```text
refactor(cars): move list reliability calculation to service
refactor(cars): replace list ViewBag data with view model
refactor(startup): organize service registrations
feat(ai): implement car price insight analysis
docs(testing): add regression checklist
```

---

# Önerilen Sıra

```text
1. Görev 1
2. Görev 2
3. Görev 3
4. Görev 4
5. Görev 5
6. Görev 6
7. Görev 7
8. Görev 8
9. Görev 9
10. Görev 10
11. Görev 11
12. Görev 12
13. Görev 13
14. Görev 17
15. Görev 14
16. Görev 15
17. Görev 16
18. AI Görev 1
19. AI Görev 2
20. AI Görev 3
21. AI Görev 4
22. AI Görev 5
23. AI Görev 6
```

Bu sıra uygulandığında mimari refactor tarafı büyük oranda temizlenmiş olur. Sonrasında AI özellikleri daha az riskle eklenir.
