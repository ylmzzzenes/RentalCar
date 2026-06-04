# Raporlar

Tez ve performans çalışmalarına ait metin raporları.

| Dosya | Konu |
|-------|------|
| `VERI_SETI_RAPORU.md` | Veri kaynağı, ön işleme, ML eğitim seti |
| `DATABASE_PERFORMANCE_RAPORU.md` | SQL Server vs MongoDB T1–T10 benchmark |

Yeniden üretim:

```powershell
dotnet run --project RentalCar.ImportTool -- --benchmark-db
```

Çıktı: `RentalCar.Web/benchmark-output/` (gitignore — yerel çalıştırma sonrası).
