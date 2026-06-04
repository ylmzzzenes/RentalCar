using Microsoft.EntityFrameworkCore;
using RentalCar.Domain.Entities;
using RentalCar.Infrastructure.Persistence.Context;



namespace RentalCar.ImportTool.Benchmark;



internal static class DatabaseBenchmarkRunner

{

    private const int WarmupIterations = 2;

    private const int MeasureIterations = 20;



    public static async Task<DatabaseScaleResult> RunAsync(

        RentalCarContext db,

        MongoBenchmarkStore mongo,

        int listingCount,

        CancellationToken ct)

    {

        var sql = new SqlBenchmarkStore(db);

        var filter = DummyCarFactory.DefaultFilterCriteria();

        const decimal minPrice = 500_000m;

        const decimal maxPrice = 1_500_000m;



        var sampleIds = await sql.GetSampleCarIdsAsync(10, ct);

        var detailId = sampleIds.FirstOrDefault();

        if (detailId == 0 && sampleIds.Count > 0)

            detailId = sampleIds[0];



        var compareIds = sampleIds.Take(3).ToList();

        if (compareIds.Count < 3 && sampleIds.Count > 0)

            compareIds = sampleIds.Take(Math.Min(3, sampleIds.Count)).ToList();



        Car? anchorCar = null;

        if (detailId > 0)

            anchorCar = await db.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == detailId, ct);



        if (mongo.IsAvailable)

            await mongo.EnsureFavoriteCollectionIndexAsync(ct);



        await sql.CleanupBenchmarkWritesAsync(ct);



        var result = new DatabaseScaleResult { ListingCount = listingCount };



        foreach (var (testId, testName) in BenchmarkTestCatalog.All)

        {

            await WarmupTestAsync(testId, sql, mongo, filter, minPrice, maxPrice, detailId, anchorCar, compareIds, ct);



            var sqlSamples = new List<long>();

            var mongoSamples = new List<long>();

            var sqlErrors = 0;

            var mongoErrors = 0;



            for (var i = 0; i < MeasureIterations; i++)

            {

                try

                {

                    var ms = await RunSqlTestAsync(testId, sql, filter, minPrice, maxPrice, detailId, compareIds, i, ct);

                    if (ms >= 0) sqlSamples.Add(ms);

                    else sqlErrors++;

                }

                catch

                {

                    sqlErrors++;

                }



                if (mongo.IsAvailable)

                {

                    try

                    {

                        var ms = await RunMongoTestAsync(testId, mongo, filter, minPrice, maxPrice, detailId, anchorCar, compareIds, i, ct);

                        if (ms >= 0) mongoSamples.Add(ms);

                        else mongoErrors++;

                    }

                    catch

                    {

                        mongoErrors++;

                    }

                }

            }



            var sqlMetrics = BenchmarkStats.FromSamples(sqlSamples);

            sqlMetrics.ErrorCount = sqlErrors;



            DatabaseSideMetrics? mongoMetrics = null;

            if (mongo.IsAvailable)

            {

                mongoMetrics = BenchmarkStats.FromSamples(mongoSamples);

                mongoMetrics.ErrorCount = mongoErrors;

            }



            result.Tests.Add(new DatabaseTestResult

            {

                TestId = testId,

                TestName = testName,

                SqlServer = sqlMetrics,

                MongoDB = mongoMetrics

            });



            Console.WriteLine($"    {testId} {testName}: SQL {sqlMetrics.AvgMs:F1} ms (p95 {sqlMetrics.P95Ms:F0}) | Mongo {(mongoMetrics?.AvgMs.ToString("F1") ?? "N/A")} ms");

        }



        await sql.CleanupBenchmarkWritesAsync(ct);



        var t2 = result.Tests.FirstOrDefault(t => t.TestId == "T2");

        var t5 = result.Tests.FirstOrDefault(t => t.TestId == "T5");

        if (t2 is not null && t5 is not null)

        {

            result.QueryA_FilteredSearch = LegacyFromTest(t2);

            result.QueryB_DetailLoad = LegacyFromTest(t5);

        }



        return result;

    }



    private static QueryTimingMs LegacyFromTest(DatabaseTestResult t) => new()

    {

        SqlServer_AvgMs = t.SqlServer.AvgMs,

        SqlServer_MinMs = t.SqlServer.MinMs,

        SqlServer_MaxMs = t.SqlServer.MaxMs,

        MongoDB_AvgMs = t.MongoDB?.AvgMs,

        MongoDB_MinMs = t.MongoDB?.MinMs,

        MongoDB_MaxMs = t.MongoDB?.MaxMs,

        Iterations = t.SqlServer.OperationCount

    };



    private static async Task WarmupTestAsync(

        string testId,

        SqlBenchmarkStore sql,

        MongoBenchmarkStore mongo,

        CarListFilterCriteria filter,

        decimal minPrice,

        decimal maxPrice,

        int detailId,

        Car? anchorCar,

        IReadOnlyList<int> compareIds,

        CancellationToken ct)

    {

        for (var i = 0; i < WarmupIterations; i++)

        {

            _ = await RunSqlTestAsync(testId, sql, filter, minPrice, maxPrice, detailId, compareIds, i, ct);

            if (mongo.IsAvailable)

                _ = await RunMongoTestAsync(testId, mongo, filter, minPrice, maxPrice, detailId, anchorCar, compareIds, i, ct);

        }

    }



    private static Task<long> RunSqlTestAsync(

        string testId,

        SqlBenchmarkStore sql,

        CarListFilterCriteria filter,

        decimal minPrice,

        decimal maxPrice,

        int detailId,

        IReadOnlyList<int> compareIds,

        int sequence,

        CancellationToken ct) =>

        testId switch

        {

            "T1" => sql.RunT1_ListAllAsync(ct),

            "T2" => sql.RunT2_BrandModelAsync(filter, ct),

            "T3" => sql.RunT3_PriceRangeAsync(minPrice, maxPrice, ct),

            "T4" => sql.RunT4_CityFuelTransmissionAsync(filter, ct),

            "T5" => detailId > 0 ? sql.RunDetailLoadAsync(detailId, ct) : Task.FromResult(0L),

            "T6" => detailId > 0 ? sql.RunT6_SimilarAsync(detailId, ct) : Task.FromResult(0L),

            "T7" => detailId > 0 ? sql.RunT7_AddFavoriteAsync(detailId, sequence, ct) : Task.FromResult(0L),

            "T8" => detailId > 0 ? sql.RunT8_AddCommentAsync(detailId, sequence, ct) : Task.FromResult(0L),

            "T9" => compareIds.Count >= 1 ? sql.RunT9_CompareThreeAsync(compareIds, ct) : Task.FromResult(0L),

            "T10" => sql.RunT10_AdminPendingAsync(ct),

            _ => Task.FromResult(-1L)

        };



    private static Task<long> RunMongoTestAsync(

        string testId,

        MongoBenchmarkStore mongo,

        CarListFilterCriteria filter,

        decimal minPrice,

        decimal maxPrice,

        int detailId,

        Car? anchorCar,

        IReadOnlyList<int> compareIds,

        int sequence,

        CancellationToken ct) =>

        testId switch

        {

            "T1" => mongo.RunT1_ListAllAsync(ct),

            "T2" => mongo.RunT2_BrandModelAsync(filter, ct),

            "T3" => mongo.RunT3_PriceRangeAsync(minPrice, maxPrice, ct),

            "T4" => mongo.RunT4_CityFuelTransmissionAsync(filter, ct),

            "T5" => detailId > 0 ? mongo.RunT5_DetailFullAsync(detailId, ct) : Task.FromResult(-1L),

            "T6" => detailId > 0 && anchorCar is not null

                ? mongo.RunT6_SimilarAsync(detailId, anchorCar.Brand ?? "", anchorCar.ModelYear, ct)

                : Task.FromResult(-1L),

            "T7" => detailId > 0 ? mongo.RunT7_AddFavoriteSimulatedAsync(detailId, ct) : Task.FromResult(-1L),

            "T8" => detailId > 0 ? mongo.RunT8_AddCommentEmbedAsync(detailId, sequence, ct) : Task.FromResult(-1L),

            "T9" => compareIds.Count >= 1 ? mongo.RunT9_CompareThreeAsync(compareIds, ct) : Task.FromResult(-1L),

            "T10" => mongo.RunT10_AdminPendingAsync(ct),

            _ => Task.FromResult(-1L)

        };

}


