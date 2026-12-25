using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RentalCar.Domain.Entities;
using RentalCar.Infrastructure.Persistence.Context;

namespace RentalCar.Infrastructure.Identity;

public static class IdentitySeedData
{
    private const string AdminUser = "Admin";
    private const string AdminEmail = "admin@enesyilmaz.com";

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var scopedProvider = scope.ServiceProvider;

        var context = scopedProvider.GetRequiredService<RentalCarContext>();
        await context.Database.MigrateAsync();

        var roleManager = scopedProvider.GetRequiredService<RoleManager<AppRole>>();
        var userManager = scopedProvider.GetRequiredService<UserManager<AppUser>>();

        var roles = new[] { "Admin", "User" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new AppRole { Name = role });
            }
        }

        var user = await userManager.FindByNameAsync(AdminUser);
        var adminPassword = scopedProvider.GetRequiredService<IConfiguration>()["AdminSeed:Password"];
        if (user == null && !string.IsNullOrWhiteSpace(adminPassword))
        {
            user = new AppUser
            {
                FullName = "Enes Yılmaz",
                UserName = AdminUser,
                Email = AdminEmail,
                PhoneNumber = "05458309222"
            };

            await userManager.CreateAsync(user, adminPassword);
        }

        if (user != null && !await userManager.IsInRoleAsync(user, "Admin"))
        {
            await userManager.AddToRoleAsync(user, "Admin");
        }

        await RemoveSeedCarsAsync(context);
    }

    /// <summary>
    /// Demo ilanlar (IdentitySeedData ile eklenen VIN / plaka desenli kayıtlar).
    /// </summary>
    internal static bool IsSeedListing(Car car)
    {
        if (!string.IsNullOrWhiteSpace(car.Vin) &&
            car.Vin.StartsWith("VIN", StringComparison.OrdinalIgnoreCase) &&
            car.Vin.Length >= 11)
            return true;

        if (!string.IsNullOrWhiteSpace(car.Plate) &&
            car.Plate.StartsWith("34 ABC ", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private static async Task RemoveSeedCarsAsync(RentalCarContext context)
    {
        var seedCars = (await context.Cars.ToListAsync()).Where(IsSeedListing).ToList();
        if (seedCars.Count == 0)
            return;

        await RemoveCarsAndDependenciesAsync(context, seedCars);
    }

    /// <summary>
    /// En son eklenen ilanı (en yüksek Id) bırakır, diğer tüm ilanları ve bağlı kayıtları siler.
    /// </summary>
    public static async Task<int> RemoveAllCarsExceptLatestAsync(RentalCarContext context)
    {
        var latestId = await context.Cars.MaxAsync(c => (int?)c.Id);
        if (latestId is null)
            return 0;

        var toRemove = await context.Cars.Where(c => c.Id != latestId.Value).ToListAsync();
        if (toRemove.Count == 0)
            return 0;

        await RemoveCarsAndDependenciesAsync(context, toRemove);
        return toRemove.Count;
    }

    private static async Task RemoveCarsAndDependenciesAsync(RentalCarContext context, IReadOnlyList<Car> cars)
    {
        if (cars.Count == 0)
            return;

        var carIds = cars.Select(c => c.Id).ToList();

        var purchases = await context.Purchases
            .Where(p => carIds.Contains(p.CarId))
            .ToListAsync();
        if (purchases.Count > 0)
            context.Purchases.RemoveRange(purchases);

        var rentals = await context.Rentals
            .Where(r => carIds.Contains(r.CarId))
            .ToListAsync();
        if (rentals.Count > 0)
            context.Rentals.RemoveRange(rentals);

        context.Cars.RemoveRange(cars);
        await context.SaveChangesAsync();
    }
}
