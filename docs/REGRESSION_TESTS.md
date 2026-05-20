# RentalCar — Regression Test Checklist

Refactor sonrası manuel test listesi. Her satır için **Sonuç**: Geçti / Kaldı / Atlandı.

---

## 1. Listeleme

| Test | Sonuç | Detay |
|------|--------|--------|
| Liste sayfası açılır (`/CarBrowse/List`) | | HTTP 200, araç kartları görünür |
| Marka filtresi | | Sonuç daralır, marka eşleşir |
| Model filtresi | | Sonuç daralır |
| Genel arama (`searchString`) | | |
| Fiyat aralığı (min/max) | | |
| Km aralığı (min/max) | | |
| Yakıt / vites / kasa tipi | | |
| Filtre yokken LLM önerisi yok | | |
| Filtre varken LLM önerileri gelir | | |
| Güven skoru badge’leri | | |
| Form değerleri filtre sonrası korunur | | |
| Anonim: sadece onaylı araçlar | | |
| Admin: onaysız araçlar da listede | | |
| `/Home/List` → `CarBrowse/List` yönlendirmesi | | |

---

## 2. Detay

| Test | Sonuç | Detay |
|------|--------|--------|
| Detay açılır (`/CarBrowse/Details/{id}`) | | |
| Reliability skoru / açıklama | | |
| Listing insights | | |
| Yorumlar listelenir | | |
| Ortalama puan / kullanıcı puanı | | |
| Favori durumu | | |
| Benzer / önerilen araçlar | | |
| Admin: reliability faktör detayı | | |

---

## 3. Interaction

| Test | Sonuç | Detay |
|------|--------|--------|
| Favori ekle / çıkar | | Detay sayfasına döner |
| Puan ver (1–5) | | |
| Yorum ekle | | |
| Giriş yapmadan interaction → login/challenge | | |

---

## 4. Management

| Test | Sonuç | Detay |
|------|--------|--------|
| Create form (`/CarManagement/Index`) | | |
| Resimsiz create | | |
| Resimli create | | |
| Upload klasörüne dosya düşer | | |
| Create sonrası detay redirect | | |
| Edit (admin) | | |
| Delete confirm (admin) | | |

---

## 5. Auth / Admin

| Test | Sonuç | Detay |
|------|--------|--------|
| Anonim liste | | |
| Giriş yapmış kullanıcı liste | | |
| Admin liste | | |
| Admin panel araç onay toggle | | |

---

## 6. AI (placeholder)

| Test | Sonuç | Detay |
|------|--------|--------|
| Price insight (detay) | | AI Görev 4 sonrası |
| Listing quality analyzer | | |
| Chat / tool layer | | |
| Recommendation (liste filtreli) | | |

---

## Özet tablosu

| Alan | Geçen | Kalan | Atlanan |
|------|-------|-------|---------|
| Listeleme | | | |
| Detay | | | |
| Interaction | | | |
| Management | | | |
| Auth/Admin | | | |
| AI | | | |
