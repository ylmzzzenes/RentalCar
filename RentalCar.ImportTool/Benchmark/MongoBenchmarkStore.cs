using System.Diagnostics;
using MongoDB.Bson;
using MongoDB.Driver;
using RentalCar.Domain.Entities;
using RentalCar.Domain.Enums;

namespace RentalCar.ImportTool.Benchmark;

internal sealed class MongoBenchmarkStore
{
    private readonly IMongoCollection<BenchmarkCarDocument> _collection;
    private readonly bool _available;

    public MongoBenchmarkStore(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            _collection = null!;
            _available = false;
            return;
        }

        try
        {
            var client = new MongoClient(connectionString);
            var db = client.GetDatabase(BenchmarkConstants.MongoDatabase);
            _collection = db.GetCollection<BenchmarkCarDocument>(BenchmarkConstants.MongoCollection);
            _available = true;
        }
        catch
        {
            _collection = null!;
            _available = false;
        }
    }

    public bool IsAvailable => _available;

    public async Task EnsureIndexesAsync(CancellationToken ct = default)
    {
        if (!_available) return;

        var keys = Builders<BenchmarkCarDocument>.IndexKeys
            .Ascending(x => x.Brand)
            .Ascending(x => x.Model)
            .Ascending(x => x.ModelYear)
            .Ascending(x => x.OdometerKm)
            .Ascending(x => x.City);

        await _collection.Indexes.CreateOneAsync(
            new CreateIndexModel<BenchmarkCarDocument>(keys),
            cancellationToken: ct);
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        if (!_available) return;
        await _collection.DeleteManyAsync(
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Vin, $"^{BenchmarkConstants.VinPrefix}"),
            ct);
    }

    public async Task BulkInsertDocumentsAsync(IReadOnlyList<BenchmarkCarDocument> docs, CancellationToken ct = default)
    {
        if (!_available || docs.Count == 0) return;

        const int batchSize = 1000;
        for (var offset = 0; offset < docs.Count; offset += batchSize)
        {
            var batch = docs.Skip(offset).Take(batchSize).ToList();
            await _collection.InsertManyAsync(batch, cancellationToken: ct);
        }
    }

    public async Task<long> RunFilteredSearchAsync(CarListFilterCriteria f, CancellationToken ct = default)
    {
        if (!_available) return -1;

        var sw = Stopwatch.StartNew();
        var filter = Builders<BenchmarkCarDocument>.Filter.And(
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Vin, $"^{BenchmarkConstants.VinPrefix}"),
            Builders<BenchmarkCarDocument>.Filter.Eq(x => x.IsApproved, true),
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Brand, new MongoDB.Bson.BsonRegularExpression(f.Brand, "i")),
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Model, new MongoDB.Bson.BsonRegularExpression(f.Model, "i")),
            Builders<BenchmarkCarDocument>.Filter.Gte(x => x.ModelYear, f.MinYear),
            Builders<BenchmarkCarDocument>.Filter.Lte(x => x.ModelYear, f.MaxYear),
            Builders<BenchmarkCarDocument>.Filter.Gte(x => x.OdometerKm, f.MinKm),
            Builders<BenchmarkCarDocument>.Filter.Lte(x => x.OdometerKm, f.MaxKm),
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.City, new MongoDB.Bson.BsonRegularExpression(f.City, "i")));

        _ = await _collection.Find(filter)
            .SortByDescending(x => x.CreatedOn)
            .Limit(100)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunDetailLoadAsync(int carId, CancellationToken ct = default)
    {
        if (!_available) return -1;

        var sw = Stopwatch.StartNew();
        _ = await _collection.Find(x => x.Id == carId).FirstOrDefaultAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<int> CountAsync(CancellationToken ct = default)
    {
        if (!_available) return 0;
        return (int)await _collection.CountDocumentsAsync(
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Vin, $"^{BenchmarkConstants.VinPrefix}"),
            cancellationToken: ct);
    }

    private static FilterDefinition<BenchmarkCarDocument> BenchApprovedFilter() =>
        Builders<BenchmarkCarDocument>.Filter.And(
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Vin, $"^{BenchmarkConstants.VinPrefix}"),
            Builders<BenchmarkCarDocument>.Filter.Eq(x => x.IsApproved, true));

    public async Task<long> RunT1_ListAllAsync(CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        _ = await _collection.Find(BenchApprovedFilter())
            .SortByDescending(x => x.CreatedOn)
            .Limit(100)
            .ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT2_BrandModelAsync(CarListFilterCriteria f, CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        var filter = Builders<BenchmarkCarDocument>.Filter.And(
            BenchApprovedFilter(),
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Brand, new MongoDB.Bson.BsonRegularExpression(f.Brand, "i")),
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Model, new MongoDB.Bson.BsonRegularExpression(f.Model, "i")));
        _ = await _collection.Find(filter).SortByDescending(x => x.CreatedOn).Limit(100).ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT3_PriceRangeAsync(decimal minPrice, decimal maxPrice, CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        var filter = Builders<BenchmarkCarDocument>.Filter.And(
            BenchApprovedFilter(),
            Builders<BenchmarkCarDocument>.Filter.Gte(x => x.ListedPrice, minPrice),
            Builders<BenchmarkCarDocument>.Filter.Lte(x => x.ListedPrice, maxPrice));
        _ = await _collection.Find(filter).SortBy(x => x.ListedPrice).Limit(100).ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT4_CityFuelTransmissionAsync(CarListFilterCriteria f, CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        var filter = Builders<BenchmarkCarDocument>.Filter.And(
            BenchApprovedFilter(),
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.City, new MongoDB.Bson.BsonRegularExpression(f.City, "i")),
            Builders<BenchmarkCarDocument>.Filter.Eq(x => x.FuelType, FuelType.Benzin.ToString()),
            Builders<BenchmarkCarDocument>.Filter.Eq(x => x.Transmission, Gear.Otomatik.ToString()));
        _ = await _collection.Find(filter).SortByDescending(x => x.CreatedOn).Limit(100).ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT5_DetailFullAsync(int carId, CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        _ = await _collection.Find(x => x.Id == carId).FirstOrDefaultAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT6_SimilarAsync(int carId, string brand, int? year, CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        var y = year ?? 2020;
        var filter = Builders<BenchmarkCarDocument>.Filter.And(
            BenchApprovedFilter(),
            Builders<BenchmarkCarDocument>.Filter.Eq(x => x.Brand, brand),
            Builders<BenchmarkCarDocument>.Filter.Gte(x => x.ModelYear, y - 2),
            Builders<BenchmarkCarDocument>.Filter.Lte(x => x.ModelYear, y + 2),
            Builders<BenchmarkCarDocument>.Filter.Ne(x => x.Id, carId));
        _ = await _collection.Find(filter).Limit(8).ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT7_AddFavoriteSimulatedAsync(int carId, CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        var favDoc = new BsonDocument
        {
            { "userId", BenchmarkConstants.BenchmarkUserId },
            { "carId", carId },
            { "at", DateTime.UtcNow }
        };
        var favColl = _collection.Database.GetCollection<BsonDocument>("bench_favorites");
        await favColl.InsertOneAsync(favDoc, cancellationToken: ct);
        await favColl.DeleteOneAsync(
            Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("userId", BenchmarkConstants.BenchmarkUserId),
                Builders<BsonDocument>.Filter.Eq("carId", carId)),
            ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT8_AddCommentEmbedAsync(int carId, int sequence, CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        var comment = new BenchmarkCommentEmbed
        {
            Id = -sequence,
            UserId = BenchmarkConstants.BenchmarkUserId,
            Content = $"Benchmark mongo yorum #{sequence}",
            CreatedOn = DateTime.UtcNow
        };
        var update = Builders<BenchmarkCarDocument>.Update.Push(x => x.Comments, comment);
        await _collection.UpdateOneAsync(x => x.Id == carId, update, cancellationToken: ct);
        var pull = Builders<BenchmarkCarDocument>.Update.PullFilter(
            x => x.Comments,
            c => c.Id == comment.Id);
        await _collection.UpdateOneAsync(x => x.Id == carId, pull, cancellationToken: ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT9_CompareThreeAsync(IReadOnlyList<int> carIds, CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        _ = await _collection.Find(x => carIds.Contains(x.Id)).ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task<long> RunT10_AdminPendingAsync(CancellationToken ct = default)
    {
        if (!_available) return -1;
        var sw = Stopwatch.StartNew();
        var filter = Builders<BenchmarkCarDocument>.Filter.And(
            Builders<BenchmarkCarDocument>.Filter.Regex(x => x.Vin, $"^{BenchmarkConstants.VinPrefix}"),
            Builders<BenchmarkCarDocument>.Filter.Eq(x => x.IsApproved, false));
        _ = await _collection.Find(filter).SortBy(x => x.CreatedOn).Limit(100).ToListAsync(ct);
        sw.Stop();
        return sw.ElapsedMilliseconds;
    }

    public async Task EnsureFavoriteCollectionIndexAsync(CancellationToken ct = default)
    {
        if (!_available) return;
        var favColl = _collection.Database.GetCollection<BsonDocument>("bench_favorites");
        var keys = Builders<BsonDocument>.IndexKeys.Ascending("userId").Ascending("carId");
        await favColl.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(keys), cancellationToken: ct);
    }
}
