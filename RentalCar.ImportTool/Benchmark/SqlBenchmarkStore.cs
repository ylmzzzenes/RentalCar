using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;
using RentalCar.Infrastructure.Persistence.Context;

namespace RentalCar.ImportTool.Benchmark;

internal sealed class SqlBenchmarkStore
{
    private readonly RentalCarContext _db;

    public SqlBenchmarkStore(RentalCarContext db) => _db = db;

    public async Task<int> CountBenchmarkCarsAsync(CancellationToken ct = default) =>
        await _db.Cars.AsNoTracking()
            .CountAsync(c => c.Vin != null && c.Vin.StartsWith(BenchmarkConstants.VinPrefix), ct);

    public async Task ClearBenchmarkCarsAsync(CancellationToken ct = default)
    {
        var benchIds = await _db.Cars
            .Where(c => c.Vin != null && c.Vin.StartsWith(BenchmarkConstants.VinPrefix))
            .Select(c => c.Id)
            .ToListAsync(ct);

        if (benchIds.Count == 0) return;

        await _db.CarComments.Where(x => benchIds.Contains(x.CarId)).ExecuteDeleteAsync(ct);
        await _db.CarRatings.Where(x => benchIds.Contains(x.CarId)).ExecuteDeleteAsync(ct);
        await _db.Favorites.Where(x => benchIds.Contains(x.CarId)).ExecuteDeleteAsync(ct);
        await _db.Cars.Where(c => benchIds.Contains(c.Id)).ExecuteDeleteAsync(ct);
    }

    public async Task<int> SeedAsync(
        int targetCount,
        MongoBenchmarkStore? mongo,
        IProgress<string>? progress,
        CancellationToken ct = default)
    {
        await ClearBenchmarkCarsAsync(ct);
        if (mongo?.IsAvailable == true)
            await mongo.ClearAsync(ct);

        const int batchSize = 500;
        var inserted = 0;
        var sw = Stopwatch.StartNew();
        if (mongo?.IsAvailable == true)
            await mongo.EnsureIndexesAsync(ct);

        while (inserted < targetCount)
        {
            var take = Math.Min(batchSize, targetCount - inserted);
            var batch = new List<Car>(take);
            for (var i = 0; i < take; i++)
                batch.Add(DummyCarFactory.Create(inserted + i + 1));

            _db.Cars.AddRange(batch);
            await _db.SaveChangesAsync(ct);

            if (mongo?.IsAvailable == true)
            {
                var docs = batch.Select(c => BenchmarkCarDocument.FromCar(c, c.Id)).ToList();
                await mongo.BulkInsertDocumentsAsync(docs, ct);
            }

            _db.ChangeTracker.Clear();
            inserted += take;
            progress?.Report($"SQL: {inserted:N0}/{targetCount:N0} ilan ({sw.Elapsed.TotalSeconds:F1}s)");
        }

        return inserted;
    }

    public async Task<List<int>> GetSampleCarIdsAsync(int count, CancellationToken ct = default) =>
        await _db.Cars.AsNoTracking()
            .Where(c => c.Vin != null && c.Vin.StartsWith(BenchmarkConstants.VinPrefix))
            .OrderBy(c => c.Id)
            .Take(count)
            .Select(c => c.Id)
            .ToListAsync(ct);

    public async Task<long> RunFilteredSearchAsync(CarListFilterCriteria f, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        _ = await _db.Cars.AsNoTracking()
            .Where(c => c.Vin != null && c.Vin.StartsWith(BenchmarkConstants.VinPrefix))
            .Where(c => c.IsApproved)
            .Where(c => c.Brand != null && c.Brand.Contains(f.Brand))
            .Where(c => c.Model != null && c.Model.Contains(f.Model))
            .Where(c => c.ModelYear >= f.MinYear && c.ModelYear <= f.MaxYear)
            .Where(c => c.OdometerKm >= f.MinKm && c.OdometerKm <= f.MaxKm)
            .Where(c => c.City != null && c.City.Contains(f.City))
            .OrderByDescending(c => c.CreatedOn)
            .Take(100)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    /// <summary>Sorgu B: ilan + yorumlar + puanlar (CarInteraction benzeri).</summary>
    public async Task<long> RunDetailLoadAsync(int carId, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();

        var car = await _db.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == carId, ct);
        if (car is null)
        {
            sw.Stop();
            return sw.ElapsedMilliseconds;
        }

        _ = await _db.CarComments.AsNoTracking()
            .Where(x => x.CarId == carId)
            .OrderByDescending(x => x.CreatedOn)
            .Take(50)
            .ToListAsync(ct);

        _ = await _db.CarRatings.AsNoTracking()
            .Where(x => x.CarId == carId)
            .ToListAsync(ct);

        _ = await _db.Cars.AsNoTracking()
            .Where(x => x.Id != carId && x.IsApproved
                && x.Brand == car.Brand
                && x.ModelYear >= (car.ModelYear ?? 0) - 2
                && x.ModelYear <= (car.ModelYear ?? 0) + 2)
            .Take(8)
            .ToListAsync(ct);

        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    private IQueryable<Car> BenchApprovedQuery() =>
        _db.Cars.AsNoTracking()
            .Where(c => c.Vin != null && c.Vin.StartsWith(BenchmarkConstants.VinPrefix))
            .Where(c => c.IsApproved);

    private IQueryable<Car> BenchAllQuery() =>
        _db.Cars.AsNoTracking()
            .Where(c => c.Vin != null && c.Vin.StartsWith(BenchmarkConstants.VinPrefix));

    public async Task<long> RunT1_ListAllAsync(CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        _ = await BenchApprovedQuery()
            .OrderByDescending(c => c.CreatedOn)
            .Take(100)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT2_BrandModelAsync(CarListFilterCriteria f, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        _ = await BenchApprovedQuery()
            .Where(c => c.Brand != null && c.Brand.Contains(f.Brand))
            .Where(c => c.Model != null && c.Model.Contains(f.Model))
            .OrderByDescending(c => c.CreatedOn)
            .Take(100)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT3_PriceRangeAsync(decimal minPrice, decimal maxPrice, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        _ = await BenchApprovedQuery()
            .Where(c => c.ListedPrice >= minPrice && c.ListedPrice <= maxPrice)
            .OrderBy(c => c.ListedPrice)
            .Take(100)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT4_CityFuelTransmissionAsync(CarListFilterCriteria f, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        _ = await BenchApprovedQuery()
            .Where(c => c.City != null && c.City.Contains(f.City))
            .Where(c => c.FuelType == FuelType.Benzin)
            .Where(c => c.Transmission == Gear.Otomatik)
            .OrderByDescending(c => c.CreatedOn)
            .Take(100)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT6_SimilarAsync(int carId, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var car = await _db.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == carId, ct);
        if (car is null)
        {
            sw.Stop();
            return sw.ElapsedMilliseconds;
        }

        _ = await BenchApprovedQuery()
            .Where(x => x.Id != carId
                && x.Brand == car.Brand
                && x.ModelYear >= (car.ModelYear ?? 0) - 2
                && x.ModelYear <= (car.ModelYear ?? 0) + 2)
            .Take(8)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT7_AddFavoriteAsync(int carId, int sequence, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        await BenchmarkUserProvisioner.EnsureBenchmarkUserAsync(_db, ct);
        var fav = new Favorite
        {
            CarId = carId,
            UserId = BenchmarkConstants.BenchmarkUserId,
            CreatedOn = DateTime.UtcNow
        };
        _db.Favorites.Add(fav);
        await _db.SaveChangesAsync(ct);
        _db.Favorites.Remove(fav);
        await _db.SaveChangesAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT8_AddCommentAsync(int carId, int sequence, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        await BenchmarkUserProvisioner.EnsureBenchmarkUserAsync(_db, ct);
        var comment = new CarComment
        {
            CarId = carId,
            UserId = BenchmarkConstants.BenchmarkUserId,
            Content = $"Benchmark yorum #{sequence}",
            CreatedOn = DateTime.UtcNow
        };
        _db.CarComments.Add(comment);
        await _db.SaveChangesAsync(ct);
        _db.CarComments.Remove(comment);
        await _db.SaveChangesAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT9_CompareThreeAsync(IReadOnlyList<int> carIds, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        _ = await _db.Cars.AsNoTracking()
            .Where(c => carIds.Contains(c.Id))
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT10_AdminPendingAsync(CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        _ = await _db.Cars.AsNoTracking()
            .Where(c => c.Vin != null && c.Vin.StartsWith(BenchmarkConstants.VinPrefix))
            .Where(c => !c.IsApproved)
            .OrderBy(c => c.CreatedOn)
            .Take(100)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task CleanupBenchmarkWritesAsync(CancellationToken ct = default)
    {
        await _db.Favorites
            .Where(f => f.UserId == BenchmarkConstants.BenchmarkUserId)
            .ExecuteDeleteAsync(ct);
        await _db.CarComments
            .Where(c => c.UserId == BenchmarkConstants.BenchmarkUserId)
            .ExecuteDeleteAsync(ct);
    }
}
