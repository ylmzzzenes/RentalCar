# ListingReliabilityEngine — Parçalama Planı (Görev 15)

Kod değişikliği yok; uygulama sırası rehberi.

## 1. Skor kategorileri

| Kod | Metot | Ağırlık |
|-----|--------|---------|
| description | `ScoreDescription` | 0.16 |
| consistency | `ScoreConsistency` | 0.15 |
| price | `ScorePrice` | 0.22 |
| seller | `ScoreSeller` | 0.12 |
| images | `ScoreImages` | 0.13 |
| duplicate | `ScoreDuplicates` | 0.08 |
| detail | `ScoreDetailRichness` | 0.14 |

Ek: `ApplySuspicionAdjustments`, `CompletenessPenalty`, `MapLabel`, `BuildUserExplanation`.

## 2. Önerilen interface

```csharp
public interface IReliabilityScorer
{
    string Code { get; }
    double Weight { get; }
    (double Score, string? Note) Score(Car car, ListingReliabilitySignals signals);
}
```

## 3. Önerilen sınıflar

- `DescriptionReliabilityScorer`
- `ConsistencyReliabilityScorer`
- `PriceReliabilityScorer`
- `SellerReliabilityScorer`
- `ImageReliabilityScorer`
- `DuplicateReliabilityScorer`
- `DetailRichnessReliabilityScorer`
- `ListingReliabilityEngine` — yalnızca compose + adjustment + explanation

## 4. Güvenli adım sırası

1. `IReliabilityScorer` + bir scorer (ör. `DescriptionReliabilityScorer`) çıkar, engine içinde delegate et.
2. Kalan scorer’ları tek tek taşı; her adımda unit test / manuel liste-detay.
3. `ApplySuspicionAdjustments` → `SuspicionAdjustmentPolicy`.
4. `BuildUserExplanation` → `ReliabilityExplanationBuilder`.

## 5. Test önerileri (her adım)

- Aynı `CarId` için refactor öncesi/sonrası skor ±1 tolerans.
- Admin detayda faktör listesi sayısı = 7.
- Liste batch skorları null/boş liste.

## 6. Önerilen commit serisi

1. `refactor(reliability): introduce IReliabilityScorer abstraction`
2. `refactor(reliability): extract description and consistency scorers`
3. `refactor(reliability): extract price and seller scorers`
4. `refactor(reliability): extract image duplicate and detail scorers`
5. `refactor(reliability): extract suspicion and explanation builders`
