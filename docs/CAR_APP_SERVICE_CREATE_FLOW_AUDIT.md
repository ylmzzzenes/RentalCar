# CarAppService — Create Flow Audit (Görev 16)

## 1. Mevcut görevler

| Metot | Ne yapıyor |
|-------|------------|
| `Create(CreateCarRequest)` | ValidationAspect + business rules (test/demo) |
| `PrepareCarForCreate(CreateCarCommand)` | FluentValidation, business rules, entity mapping, AI enrichment, fiyat tahmini |

## 2. Create flow bileşenleri

| Bileşen | Var mı? | Nerede |
|---------|---------|--------|
| Mapping (command → entity) | Evet | `PrepareCarForCreate` inline |
| Validation | Evet | `CreateCarCommandValidator`, business rules |
| AI enrichment | Evet | `ICarAiEnrichmentService` |
| Fallback pricing | Evet | Enrichment sonrası / tahmin alanları |
| Entity hazırlama | Evet | `new Car { ... }` |

## 3. Ayrılması önerilen parçalar

| Private / blok | Önerilen servis |
|----------------|-----------------|
| Business rules (marka/model) | `CarCreateBusinessRules` veya mevcut BusinessRules genişletme |
| Entity factory | `CarCreateEntityFactory` |
| AI + pricing pipeline | `ICarCreateEnrichmentPipeline` (wraps `ICarAiEnrichmentService`) |

## 4. ICarAiEnrichmentService konumu

Application abstraction — **doğru**. Implementasyon Infrastructure (`CarAiEnrichmentService`) — uygun.

## 5. Rental fallback pricing

Ayrı `ICarPricingFallbackService` düşünülebilir; şu an enrichment içinde gömülüyse test zorlaşır.

## 6. Nihai önerilen yapı

```
CarManagementController
  → ICreateCarCommandMapper
  → ICarAppService.PrepareCarForCreate
       → ICarCreateValidator
       → ICarCreateEntityFactory
       → ICarCreateEnrichmentPipeline
  → ICarWriteService.CreateAsync
```

## 7. Refactor sırası ve commit mesajları

| Sıra | Commit |
|------|--------|
| 1 | `refactor(cars): extract car create entity factory` |
| 2 | `refactor(cars): extract create enrichment pipeline` |
| 3 | `refactor(cars): slim CarAppService to orchestration only` |

**Risk:** Orta — create akışı kritik; her adımda create + detay regression.
