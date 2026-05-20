using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Web.Mappers;
using RentalCar.Web.Services.Cars;

namespace RentalCar.Web.Extensions.ServiceCollectionExtensions;

public static class WebServicesExtensions
{
    public static IServiceCollection AddWebServices(this IServiceCollection services)
    {
        services.AddControllersWithViews();
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddDistributedMemoryCache();
        services.AddSession(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.IdleTimeout = TimeSpan.FromMinutes(45);
        });

        services.AddScoped<ICarImageStorageService, LocalCarImageStorageService>();
        services.AddScoped<ICreateCarCommandMapper, CreateCarCommandMapper>();
        services.AddScoped<ICarDetailsViewModelMapper, CarDetailsViewModelMapper>();
        services.AddScoped<ICarListPageService, CarListPageService>();
        services.AddScoped<ICarListFilterService, CarListFilterService>();
        services.AddScoped<ICarListRecommendationService, CarListRecommendationService>();
        services.AddScoped<ICarListReliabilityService, CarListReliabilityService>();

        return services;
    }
}
