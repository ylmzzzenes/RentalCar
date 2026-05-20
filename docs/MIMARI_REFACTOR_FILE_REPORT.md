# Mimari Refactor — Dosya / Sorumluluk Raporu (Görev 14)

## Öncelik listesi (top 5)

1. **CarInteractionService** (~459 satır) — çok fazla sorumluluk; öneri/chat/recommendation ayrılmalı.
2. **AIService** (~457 satır) — AI orchestration; tool routing ayrı modüllere bölünebilir.
3. **ListingReliabilityEngine** (~360 satır) — scorer sınıflarına bölünmeli (Görev 15 planı).
4. **CarListingInsightService** (~260 satır) — insight üretimi izole; interface netleştirme.
5. **AdminController** (~257 satır) — admin CRUD; Application servisine taşınabilir.

---

## Detay tablo

| Dosya | Sorumluluk | Sorun | Bölünmeli? | Önerilen sınıflar | Risk | Refactor önerisi |
|-------|------------|-------|------------|-------------------|------|------------------|
| CarInteractionService.cs | Detay DTO, favori, puan, yorum, LLM öneri | God service | Evet | CarDetailQueryService, RecommendationOrchestrator | **Yüksek** | Read path’i ayır; OpenAI çağrılarını infrastructure’da tut |
| AIService.cs | Chat completion, intent, tool dispatch | Büyük, çok bağımlı | Evet | IntentRouter, ToolExecutor | **Yüksek** | Mevcut ToolLayer ile hizala |
| ListingReliabilityEngine.cs | 7 alt skor + ceza + açıklama | Tek sınıfta tüm scorer’lar | Evet | IReliabilityScorer + *Scorer | **Orta** | Adım adım scorer extract |
| CarListingInsightService.cs | Listing insight metinleri | Web’e yakın içerik | Kısmen | IListingInsightComposer | **Orta** | Application’da kal, prompt builder ayır |
| AdminController.cs | Kullanıcı/araç/yorum admin | EF doğrudan controller’da | Evet | Admin*AppService | **Orta** | DbContext controller’dan çıkar |
| CarAppService.cs | Create validation, entity hazırlama, AI enrich | Create + test endpoint karışık | Kısmen | CarCreateOrchestrator, CarCreateValidator | **Orta** | Görev 16 planına bak |
| CarBrowseController.cs | List + Details | İyi durumda | Hayır | — | **Düşük** | Tamam |
| CarListPageService.cs | Liste orchestration | Uygun boyut | Hayır | — | **Düşük** | Tamam |
| Program.cs | Bootstrap | Extension’lara taşındı | Hayır | — | **Düşük** | Tamam |

---

## Web.Services.Cars (özet)

| Dosya | Satır | Durum |
|-------|-------|--------|
| CarListPageService | ~66 | İyi — orchestrator |
| CarListFilterService | ~61 | İyi |
| CarListRecommendationService | ~45 | İyi |
| CarListReliabilityService | ~25 | İyi |

---

*Rapor tarihi: refactor Görev 1–13 sonrası.*
