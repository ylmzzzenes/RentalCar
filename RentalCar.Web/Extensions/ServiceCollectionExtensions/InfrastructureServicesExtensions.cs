using Microsoft.EntityFrameworkCore;
using RentalCar.Application.Abstractions.Services;
using RentalCar.Application.Abstractions.Services.Cars;
using RentalCar.Infrastructure.Persistence.Context;
using RentalCar.Infrastructure.Services.Cars;
using RentalCar.Infrastructure.Services.Email;
using RentalCar.Infrastructure.Services.Purchases;
using RentalCar.Infrastructure.Services.Rentals;

namespace RentalCar.Web.Extensions.ServiceCollectionExtensions;

public static class InfrastructureServicesExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<RentalCarContext>(options =>
        {
            options.UseSqlServer(configuration.GetConnectionString("RentalCarDb"));
        });

        services.AddScoped<CarServices>();
        services.AddScoped<ICarReadService>(sp => sp.GetRequiredService<CarServices>());
        services.AddScoped<ICarWriteService>(sp => sp.GetRequiredService<CarServices>());
        services.AddScoped<RentalServices>();
        services.AddScoped<PurchaseServices>();
        services.AddScoped<ICarInteractionService, CarInteractionService>();

        services.AddScoped<IEmailSender>(_ =>
        {
            var host = configuration["EmailSender:Host"]
                ?? throw new InvalidOperationException("EmailSender:Host yapılandırılmamış.");
            var userName = configuration["EmailSender:UserName"]
                ?? throw new InvalidOperationException("EmailSender:UserName yapılandırılmamış.");
            var password = configuration["EmailSender:Password"]
                ?? throw new InvalidOperationException("EmailSender:Password yapılandırılmamış.");
            var port = configuration.GetValue<int>("EmailSender:Port");
            var enableSsl = configuration.GetValue<bool>("EmailSender:EnableSsl");

            return new SmtpEmailSender(host, port, enableSsl, userName, password);
        });

        return services;
    }
}
