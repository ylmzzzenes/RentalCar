# Veri Seti — CarSales Bitirme Tezi Raporu



**Üretim tarihi:** 2026-05-22 (Ml-Model CSV + Python pipeline + SQL Server analizi)  

**Analiz:** SQL `Cars` tablosu + harici ML pipeline (`car-price-ml-service`); ayrıntılar bu raporda özetlenmiştir.



---



## 1. Veri setinin kaynağı



### 1.1 Birincil kaynak (ML eğitimi)



Makine öğrenmesi fiyat tahmin modelinin eğitim verisi, **manuel olarak tek tek toplanmış** ikinci el araç ilanlarından oluşmaktadır. Veri seti repoda versiyonlanmaz; geliştirici makinesinde şu konumda tutulur:



| Özellik | Değer |

|---------|--------|

| **Klasör** | `C:\Users\enesy\Desktop\Ml-Model` |

| **Ham dosya** | `car_price_prediction.csv` |

| **Eğitim servisi** | `car-price-ml-service\` (Python FastAPI + scikit-learn / XGBoost) |

| **Ham kayıt sayısı** | **50.755** satır |

| **Toplama yöntemi** | İlan platformlarından **elle** kayıt (Excel/CSV olarak dışa aktarılmış) |

| **Veri yaşı** | Yaklaşık **10 ay öncesine** ait piyasa anlık görüntüsü |



> **Not:** Daha önce `son_120_arac_final (2).xlsx` (~120 satır) dosyası yalnızca **web uygulamasına demo ilan aktarımı** (`RentalCar.ImportTool`) için kullanılmıştır; **ML eğitiminin birincil kaynağı değildir**.



### 1.2 Python ML pipeline



Eğitim kodu `Ml-Model\car-price-ml-service` altındadır:



| Adım | Modül / çıktı |

|------|----------------|

| Yükleme | `src/data_loader.py` → `data/raw/cars.csv` |

| Kolon eşleme | `src/column_mapping.py` (Türkçe → İngilizce) |

| Temizleme | `src/data_cleaning.py`, `src/group_outlier_cleaning.py` |

| Özellik mühendisliği | `src/feature_engineering.py` |

| Eğitim | `src/train_price_model.py` (`test_size=0.20`, `random_state=42`) |

| API | `api/main.py` → `POST /predict`, `POST /analyze` |

| Metrikler | `reports/metrics.json`, `reports/best_model_report.md` |



**Temizleme sonrası:** 50.755 → 49.513 (global) → **48.106** satır (grup bazlı aykırı değer temizliği). Fiyat aralığı (quantile %1–%99): **114.000 – 4.925.000 TL**.



### 1.3 Uygulama veritabanı (SQL Server)



Canlı sistem verisi `RentalCarDb` connection string’i ile **SQL Server** üzerinde `Cars` tablosunda tutulur. Bu tablo ML eğitim kaynağı değil; web uygulamasının operasyonel ilan deposudur.



| Kaynak | Açıklama |

|--------|----------|

| Demo Excel import (~120 satır) | `RentalCar.ImportTool` → `son_120_arac_final (2).xlsx` |

| Web formu | `CarManagementController` → `CreateCar` |

| HTTP scriptleri | `scripts/create-bulk-listings.ps1` vb. |

| Benchmark sahte veri | `--seed-dummy` → `Vin` öneki `BENCH-` (**ML eğitimine dahil değil**) |



### 1.4 ML çıkarım (inference) entegrasyonu



Eğitilmiş model .NET reposunda değil; harici Python REST API:



| Ayar | Değer |

|------|--------|

| `AiApi:BaseUrl` | `http://localhost:8001` (Development) |

| Endpoint | `POST /predict` |

| İstek DTO | `PredictRequestDto.cs` (~35 özellik) |

| İstemci | `PricingApiClient`, `MachineLearningPriceEstimator` |



Seçilen model: **XGBRegressor** (MAPE’ye göre en iyi).



---



## 2. Veri seti büyüklüğü



### 2.1 ML eğitim seti (`car_price_prediction.csv`)



| Metrik | Değer |

|--------|--------|

| Ham kayıt | **50.755** |

| Temizlenmiş kayıt (eğitimde kullanılan) | **48.106** |

| Sütun sayısı | **16** |

| Benzersiz marka | **76** |

| Benzersiz model | **3.302** |

| Model yılı aralığı | **1951 – 2025** |

| Eğitim / test oranı | **%80 / %20** (`TEST_SIZE=0.20`) |

| Yaklaşık eğitim kaydı | **~38.485** |

| Yaklaşık test kaydı | **~9.621** |

| Random seed | **42** |



### 2.2 SQL Server — anlık durum (benchmark sonrası)



| Metrik | Değer |

|--------|--------|

| Toplam `Cars` kaydı | **50.009** (9 gerçek demo + 50.000 `BENCH-*`) |

| ML API özellik sayısı | **~35** (`PredictRequestDto`) |

| `Car` entity alan sayısı | **54** |



---



## 3. Hedef değişken



| Rol | Ham CSV | Python pipeline | .NET entity |

|-----|---------|-----------------|-------------|

| **Regresyon hedefi** | `fiyat` | `price` | `ListedPrice` |

| **Birim** | TL | TL | TL |

| **Tip** | Sürekli sayısal | Sürekli sayısal | decimal |



Ham veride fiyat: min **10.000 TL**, max **595.000.000 TL**, medyan **608.000 TL** (temizleme öncesi).



---



## 4. Kullanılan özellikler



### 4.1 Ham CSV sütunları (16)



`id`, `marka`, `seri`, `model`, `yil`, `kilometre`, `vites_tipi`, `yakit_tipi`, `kasa_tipi`, `renk`, `motor_hacmi`, `motor_gucu`, `degisen_sayisi`, `boyali_sayisi`, `kimden`, `fiyat`



### 4.2 Python pipeline’da genişletilen özellikler



Sayısal: `year`, `kilometer`, `engine_volume`, `engine_power`, `tramer_amount`, `photo_count`, `paint_changed_parts`, `painted_parts_count`



Kategorik: `brand`, `model`, `series`, `version`, `fuel_type`, `transmission`, `body_type`, `color`, `city`, `district`, `seller_type`, `damage_record`



Mühendislik: `car_age`, `km_per_year`, `is_new_car`, `is_high_km`, `is_low_km`, `has_damage_record`, açıklama anahtar kelime bayrakları vb.



### 4.3 .NET ML API (`PredictRequestDto`)



Backend, ilan entity’sinden ~35 alanı JSON olarak `/predict` uç noktasına iletir. Haritalama: `MachineLearningPriceEstimator.MapCarToPredict`.



---



## 5. Veri kalitesi



### 5.1 ML ham seti (n=50.755)



| Alan | Eksik oranı (%) |

|------|-----------------|

| `degisen_sayisi` | 20,5 |

| `boyali_sayisi` | 20,5 |

| `motor_gucu` | 3,3 |

| `motor_hacmi` | 3,2 |

| `model` | 0,7 |



| Metrik | Değer |

|--------|--------|

| Kilometre medyanı | 189.000 km |

| Satıcı dağılımı | Sahibinden %49,8 · Galeriden %49,0 |

| Yakıt (ilk 3) | Benzin %53,5 · LPG & Benzin %25,1 · Dizel %20,2 |



Temizleme sırasında elenen kayıtlar: fiyat null (158), fiyat aykırı (1.010), geçersiz yıl (50), geçersiz km (24), grup bazlı aykırı (1.407).



### 5.2 Model performansı (test seti, XGBRegressor)



| Metrik | Değer |

|--------|--------|

| **R²** | **0,9504** |

| **MAE** | **75.872,92 TL** |

| **RMSE** | **141.688,31 TL** |

| **MAPE** | **%11,87** |

| 5-fold CV R² (ort.) | 0,9538 ± 0,0023 |



Tahminlerin **%58,32’si** gerçek fiyattan ±%10 içinde; **%74,92’si** ±%15 içinde.



### 5.3 Güncellik uyarısı



Veri ~10 ay öncesine aittir. Model **geçmiş referans fiyat** üretir; güncel piyasa, ekspertiz ve tramer kontrolü ayrıca yapılmalıdır. CarSales uygulamasında ML kapalıyken kural tabanlı + LLM hibrit analiz tercih edilmiştir.



---



## 6. Veri setinin sınırlılıkları



1. **Veri yaşı:** ~10 aylık gecikme; enflasyon ve piyasa hareketleri model çıktısını etkiler.

2. **Manuel toplama:** Otomatik crawl değil; seçim önyargısı ve tekrarlı ilan riski vardır (temizleme ile kısmen giderilmiştir).

3. **Hasar/tramer eksikliği:** Ham CSV’de tramer tutarı ve detaylı hasar alanları sınırlı; boya/değişen sayıları ~%20 eksik.

4. **Aykırı fiyatlar:** Ham veride çok yüksek uç değerler vardır; quantile ve grup-IQR temizliği uygulanmıştır.

5. **Benchmark ayrımı:** SQL’deki 50.000 `BENCH-*` kaydı sentetiktir; ML eğitimine **dahil edilmemiştir**.

6. **Demo Excel (~120 satır):** Web demo import’u için; ML eğitim hacmini temsil etmez.



---



## 7. Tez metni — “Veri Seti” bölümü (kopyala-yapıştır)



### Veri Seti



Bu çalışmada makine öğrenmesi tabanlı fiyat tahmin modülü, Türkiye ikinci el binek araç piyasasına ait tabular veri seti ile eğitilmiş ve CarSales web uygulamasına REST API olarak entegre edilmiştir. Eğitim verisinin birincil kaynağı, geliştirici tarafından ilan platformlarından **manuel olarak tek tek toplanmış** yaklaşık **50.755** gözlemden oluşan `car_price_prediction.csv` dosyasıdır (`C:\Users\enesy\Desktop\Ml-Model`). Veri seti yaklaşık on ay öncesine ait bir piyasa anlık görüntüsünü yansıtmaktadır.



Ham veri setinde 16 sütun bulunmaktadır: marka, seri, model, model yılı, kilometre, vites tipi, yakıt tipi, kasa tipi, renk, motor hacmi, motor gücü, değişen parça sayısı, boyalı parça sayısı, satıcı tipi (kimden) ve hedef değişken olan **fiyat** (`fiyat`, TL). Veri setinde 76 farklı marka ve 3.302 farklı model yer almaktadır; model yılları 1951–2025 aralığını kapsamaktadır.



Veri ön işleme Python `car-price-ml-service` pipeline’ında gerçekleştirilmiştir. Eksik fiyat, geçersiz yıl/kilometre ve fiyat quantile (%1–%99) dışı kayıtlar elenmiş; marka-model-yıl bazında IQR yöntemiyle aykırı değer temizliği uygulanmıştır. Temizleme sonrası **48.106** kayıt model eğitiminde kullanılmıştır. Özellik mühendisliği ile araç yaşı, yıllık kilometre, hasar bayrakları ve metin tabanlı anahtar kelime göstergeleri türetilmiştir.



Regresyon probleminin hedef değişkeni **ilan fiyatıdır** (sürekli sayısal, TL). Eğitim-test ayrımı %80 eğitim / %20 test (`random_state=42`) olarak yapılmıştır. Beş farklı regresyon modeli (Random Forest, Gradient Boosting, HistGradientBoosting, XGBoost, LightGBM) karşılaştırılmış; **XGBRegressor** en düşük MAPE ile seçilmiştir. Test setinde R² = **0,9504**, MAE = **75.873 TL**, RMSE = **141.688 TL**, MAPE = **%11,87** elde edilmiştir.



Eğitilmiş model FastAPI servisi (`POST /predict`) üzerinden CarSales backend’ine bağlanmıştır. Backend, ilan entity’sinden yaklaşık 35 özelliği JSON olarak iletmektedir (`PredictRequestDto`). Model çıktısı referans fiyat ve alt/üst band olarak yorumlanmalı; güncel piyasa koşulları için kural tabanlı ve büyük dil modeli destekli hibrit analiz katmanı birlikte kullanılmaktadır.



Web uygulaması veritabanındaki ilanlar (`Cars` tablosu) operasyonel amaçlıdır; performans benchmark’ları için üretilen 50.000 sentetik `BENCH-*` kaydı makine öğrenmesi eğitimine dahil edilmemiştir. Demo amaçlı ~120 satırlık Excel import dosyası (`son_120_arac_final`) yalnızca uygulama içi örnek ilanlar içindir.



---



## 8. Özet tablo



| Özellik | Değer |

|---------|--------|

| **Veri kaynağı** | Manuel toplanmış CSV (`Ml-Model\car_price_prediction.csv`) |

| **Toplam kayıt (ham)** | **50.755** |

| **Toplam kayıt (temizlenmiş)** | **48.106** |

| **Toplam özellik (ham)** | 16 sütun + mühendislik özellikleri |

| **Hedef değişken** | `fiyat` / `price` (TL) |

| **Eğitim/test oranı** | %80 / %20 (seed=42) |

| **En iyi model** | XGBRegressor — R²=0,9504, MAE≈75.873 TL, RMSE≈141.688 TL |

| **Eksik veri** | Boya/değişen ~%20; motor alanları ~%3 |

| **Veri güncelliği** | ~10 ay öncesi; referans fiyat yaklaşımı |

| **Sınırlılıklar** | Veri yaşı, manuel toplama, sınırlı tramer alanı, benchmark/demo ayrımı |



---



## 9. Doğrulama checklist (tez savunması)



- [x] Ham CSV satır sayısı: **50.755**

- [x] Train/test oranı: **%80/%20**, seed **42**

- [x] R², MAE, RMSE: `ml-metrics.json` ve `best_model_report.md` ile uyumlu

- [x] `BENCH-*` kayıtlarının eğitime karışmadığı belgelendi

- [ ] Veri toplama dönemini (ay/yıl aralığı) tezde net yazın

- [ ] Manuel toplama sürecini (platform, örnekleme kriteri) kısa metodoloji paragrafı olarak ekleyin

