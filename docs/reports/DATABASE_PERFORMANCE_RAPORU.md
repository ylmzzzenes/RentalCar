# Veritabanı Performans Testleri (T1–T10)
**Üretim:** 2026-06-03 02:02:44 UTC
**İterasyon:** 20 ölçüm + 2 ısınma / test

| Database | Test | RecordCount | AvgMs | MinMs | MaxMs | P95Ms | OperationCount | ErrorCount |
|----------|------|-------------|------:|------:|------:|------:|---------------:|-----------:|
| SQL Server | T1 — Tüm ilanları listeleme | 1.000 | 13,90 | 11 | 29 | 25 | 20 | 0 |
| MongoDB | T1 — Tüm ilanları listeleme | 1.000 | 6,70 | 5 | 8 | 8 | 20 | 0 |
| SQL Server | T2 — Marka + model filtreleme | 1.000 | 3,90 | 3 | 4 | 4 | 20 | 0 |
| MongoDB | T2 — Marka + model filtreleme | 1.000 | 4,00 | 3 | 5 | 5 | 20 | 0 |
| SQL Server | T3 — Fiyat aralığı filtreleme | 1.000 | 8,20 | 7 | 10 | 9 | 20 | 0 |
| MongoDB | T3 — Fiyat aralığı filtreleme | 1.000 | 2,50 | 2 | 3 | 3 | 20 | 0 |
| SQL Server | T4 — Şehir + yakıt + vites filtreleme | 1.000 | 2,70 | 2 | 3 | 3 | 20 | 0 |
| MongoDB | T4 — Şehir + yakıt + vites filtreleme | 1.000 | 2,70 | 2 | 3 | 3 | 20 | 0 |
| SQL Server | T5 — Tek ilan detay getirme | 1.000 | 4,55 | 4 | 5 | 5 | 20 | 0 |
| MongoDB | T5 — Tek ilan detay getirme | 1.000 | 1,25 | 1 | 2 | 2 | 20 | 0 |
| SQL Server | T6 — Benzer ilanları bulma | 1.000 | 3,10 | 2 | 7 | 4 | 20 | 0 |
| MongoDB | T6 — Benzer ilanları bulma | 1.000 | 1,50 | 1 | 2 | 2 | 20 | 0 |
| SQL Server | T7 — Favori ekleme | 1.000 | 3,05 | 2 | 4 | 4 | 20 | 0 |
| MongoDB | T7 — Favori ekleme | 1.000 | 2,60 | 2 | 6 | 3 | 20 | 0 |
| SQL Server | T8 — Yorum ekleme | 1.000 | 3,05 | 2 | 4 | 4 | 20 | 0 |
| MongoDB | T8 — Yorum ekleme | 1.000 | 3,55 | 3 | 5 | 4 | 20 | 0 |
| SQL Server | T9 — Karşılaştırma (3 ilan getirme) | 1.000 | 1,00 | 0 | 2 | 1 | 20 | 0 |
| MongoDB | T9 — Karşılaştırma (3 ilan getirme) | 1.000 | 1,50 | 1 | 2 | 2 | 20 | 0 |
| SQL Server | T10 — Admin onay bekleyen ilanlar | 1.000 | 6,90 | 5 | 9 | 9 | 20 | 0 |
| MongoDB | T10 — Admin onay bekleyen ilanlar | 1.000 | 5,25 | 4 | 8 | 6 | 20 | 0 |
| SQL Server | T1 — Tüm ilanları listeleme | 5.000 | 36,05 | 33 | 42 | 42 | 20 | 0 |
| MongoDB | T1 — Tüm ilanları listeleme | 5.000 | 18,25 | 17 | 22 | 21 | 20 | 0 |
| SQL Server | T2 — Marka + model filtreleme | 5.000 | 8,55 | 7 | 11 | 10 | 20 | 0 |
| MongoDB | T2 — Marka + model filtreleme | 5.000 | 12,80 | 11 | 19 | 17 | 20 | 0 |
| SQL Server | T3 — Fiyat aralığı filtreleme | 5.000 | 15,95 | 14 | 21 | 18 | 20 | 0 |
| MongoDB | T3 — Fiyat aralığı filtreleme | 5.000 | 5,90 | 5 | 7 | 7 | 20 | 0 |
| SQL Server | T4 — Şehir + yakıt + vites filtreleme | 5.000 | 4,95 | 4 | 5 | 5 | 20 | 0 |
| MongoDB | T4 — Şehir + yakıt + vites filtreleme | 5.000 | 7,50 | 6 | 10 | 9 | 20 | 0 |
| SQL Server | T5 — Tek ilan detay getirme | 5.000 | 2,05 | 2 | 3 | 2 | 20 | 0 |
| MongoDB | T5 — Tek ilan detay getirme | 5.000 | 1,05 | 1 | 2 | 1 | 20 | 0 |
| SQL Server | T6 — Benzer ilanları bulma | 5.000 | 1,40 | 1 | 2 | 2 | 20 | 0 |
| MongoDB | T6 — Benzer ilanları bulma | 5.000 | 1,00 | 1 | 1 | 1 | 20 | 0 |
| SQL Server | T7 — Favori ekleme | 5.000 | 1,45 | 1 | 3 | 2 | 20 | 0 |
| MongoDB | T7 — Favori ekleme | 5.000 | 1,10 | 1 | 2 | 2 | 20 | 0 |
| SQL Server | T8 — Yorum ekleme | 5.000 | 1,80 | 1 | 3 | 2 | 20 | 0 |
| MongoDB | T8 — Yorum ekleme | 5.000 | 2,45 | 2 | 4 | 4 | 20 | 0 |
| SQL Server | T9 — Karşılaştırma (3 ilan getirme) | 5.000 | 0,25 | 0 | 1 | 1 | 20 | 0 |
| MongoDB | T9 — Karşılaştırma (3 ilan getirme) | 5.000 | 0,90 | 0 | 1 | 1 | 20 | 0 |
| SQL Server | T10 — Admin onay bekleyen ilanlar | 5.000 | 8,00 | 7 | 10 | 9 | 20 | 0 |
| MongoDB | T10 — Admin onay bekleyen ilanlar | 5.000 | 7,15 | 6 | 11 | 8 | 20 | 0 |
| SQL Server | T1 — Tüm ilanları listeleme | 10.000 | 64,00 | 62 | 73 | 73 | 20 | 0 |
| MongoDB | T1 — Tüm ilanları listeleme | 10.000 | 30,75 | 30 | 34 | 33 | 20 | 0 |
| SQL Server | T2 — Marka + model filtreleme | 10.000 | 14,20 | 14 | 15 | 15 | 20 | 0 |
| MongoDB | T2 — Marka + model filtreleme | 10.000 | 26,85 | 26 | 29 | 28 | 20 | 0 |
| SQL Server | T3 — Fiyat aralığı filtreleme | 10.000 | 27,95 | 26 | 31 | 30 | 20 | 0 |
| MongoDB | T3 — Fiyat aralığı filtreleme | 10.000 | 9,95 | 9 | 11 | 11 | 20 | 0 |
| SQL Server | T4 — Şehir + yakıt + vites filtreleme | 10.000 | 9,05 | 8 | 13 | 12 | 20 | 0 |
| MongoDB | T4 — Şehir + yakıt + vites filtreleme | 10.000 | 16,65 | 16 | 18 | 17 | 20 | 0 |
| SQL Server | T5 — Tek ilan detay getirme | 10.000 | 2,05 | 2 | 3 | 2 | 20 | 0 |
| MongoDB | T5 — Tek ilan detay getirme | 10.000 | 0,80 | 0 | 1 | 1 | 20 | 0 |
| SQL Server | T6 — Benzer ilanları bulma | 10.000 | 1,05 | 1 | 2 | 1 | 20 | 0 |
| MongoDB | T6 — Benzer ilanları bulma | 10.000 | 0,95 | 0 | 1 | 1 | 20 | 0 |
| SQL Server | T7 — Favori ekleme | 10.000 | 1,40 | 1 | 2 | 2 | 20 | 0 |
| MongoDB | T7 — Favori ekleme | 10.000 | 1,10 | 1 | 2 | 2 | 20 | 0 |
| SQL Server | T8 — Yorum ekleme | 10.000 | 1,65 | 1 | 2 | 2 | 20 | 0 |
| MongoDB | T8 — Yorum ekleme | 10.000 | 1,75 | 1 | 2 | 2 | 20 | 0 |
| SQL Server | T9 — Karşılaştırma (3 ilan getirme) | 10.000 | 0,05 | 0 | 1 | 0 | 20 | 0 |
| MongoDB | T9 — Karşılaştırma (3 ilan getirme) | 10.000 | 0,40 | 0 | 1 | 1 | 20 | 0 |
| SQL Server | T10 — Admin onay bekleyen ilanlar | 10.000 | 13,40 | 12 | 17 | 15 | 20 | 0 |
| MongoDB | T10 — Admin onay bekleyen ilanlar | 10.000 | 11,45 | 11 | 12 | 12 | 20 | 0 |
| SQL Server | T1 — Tüm ilanları listeleme | 50.000 | 298,95 | 296 | 307 | 306 | 20 | 0 |
| MongoDB | T1 — Tüm ilanları listeleme | 50.000 | 144,50 | 142 | 155 | 147 | 20 | 0 |
| SQL Server | T2 — Marka + model filtreleme | 50.000 | 67,60 | 66 | 72 | 68 | 20 | 0 |
| MongoDB | T2 — Marka + model filtreleme | 50.000 | 114,70 | 112 | 121 | 120 | 20 | 0 |
| SQL Server | T3 — Fiyat aralığı filtreleme | 50.000 | 128,35 | 126 | 135 | 132 | 20 | 0 |
| MongoDB | T3 — Fiyat aralığı filtreleme | 50.000 | 44,10 | 43 | 47 | 46 | 20 | 0 |
| SQL Server | T4 — Şehir + yakıt + vites filtreleme | 50.000 | 38,55 | 36 | 43 | 42 | 20 | 0 |
| MongoDB | T4 — Şehir + yakıt + vites filtreleme | 50.000 | 77,30 | 76 | 81 | 78 | 20 | 0 |
| SQL Server | T5 — Tek ilan detay getirme | 50.000 | 2,05 | 1 | 4 | 3 | 20 | 0 |
| MongoDB | T5 — Tek ilan detay getirme | 50.000 | 0,90 | 0 | 2 | 1 | 20 | 0 |
| SQL Server | T6 — Benzer ilanları bulma | 50.000 | 1,05 | 1 | 2 | 1 | 20 | 0 |
| MongoDB | T6 — Benzer ilanları bulma | 50.000 | 0,95 | 0 | 1 | 1 | 20 | 0 |
| SQL Server | T7 — Favori ekleme | 50.000 | 1,15 | 1 | 2 | 2 | 20 | 0 |
| MongoDB | T7 — Favori ekleme | 50.000 | 1,10 | 0 | 2 | 2 | 20 | 0 |
| SQL Server | T8 — Yorum ekleme | 50.000 | 1,35 | 1 | 2 | 2 | 20 | 0 |
| MongoDB | T8 — Yorum ekleme | 50.000 | 2,10 | 1 | 3 | 3 | 20 | 0 |
| SQL Server | T9 — Karşılaştırma (3 ilan getirme) | 50.000 | 0,20 | 0 | 1 | 1 | 20 | 0 |
| MongoDB | T9 — Karşılaştırma (3 ilan getirme) | 50.000 | 1,15 | 1 | 2 | 2 | 20 | 0 |
| SQL Server | T10 — Admin onay bekleyen ilanlar | 50.000 | 54,70 | 52 | 61 | 61 | 20 | 0 |
| MongoDB | T10 — Admin onay bekleyen ilanlar | 50.000 | 49,30 | 48 | 51 | 50 | 20 | 0 |

## Notlar
- Yalnızca veritabanı testleri (--benchmark-db).
