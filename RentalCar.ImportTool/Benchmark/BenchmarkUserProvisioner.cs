using Microsoft.EntityFrameworkCore;
using RentalCar.Domain.Entities;
using RentalCar.Infrastructure.Persistence.Context;

namespace RentalCar.ImportTool.Benchmark;

internal static class BenchmarkUserProvisioner
{
    public static async Task EnsureBenchmarkUserAsync(RentalCarContext db, CancellationToken ct = default)
    {
        var exists = await db.Users.AsNoTracking()
            .AnyAsync(u => u.Id == BenchmarkConstants.BenchmarkUserId, ct);
        if (exists) return;

        db.Users.Add(new AppUser
        {
            Id = BenchmarkConstants.BenchmarkUserId,
            UserName = BenchmarkConstants.BenchmarkUserEmail,
            NormalizedUserName = BenchmarkConstants.BenchmarkUserEmail.ToUpperInvariant(),
            Email = BenchmarkConstants.BenchmarkUserEmail,
            NormalizedEmail = BenchmarkConstants.BenchmarkUserEmail.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString()
        });
        await db.SaveChangesAsync(ct);
    }
}
