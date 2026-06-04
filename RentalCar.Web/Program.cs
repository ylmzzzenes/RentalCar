using Autofac;
using Autofac.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using RentalCar.Application.DependencyResolvers.Autofac;
using RentalCar.Infrastructure.Identity;
using RentalCar.Infrastructure.Persistence.Context;
using RentalCar.Web.Extensions.ServiceCollectionExtensions;
using Serilog;

namespace RentalCar
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var logDirectory = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(logDirectory);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File(
                    path: Path.Combine(logDirectory, "rentalcar-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14)
                .CreateLogger();

            var builder = WebApplication.CreateBuilder(args);
            builder.Host.UseSerilog();

            builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
            builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder =>
            {
                containerBuilder.RegisterModule(new AutofacApplicationModule());
            });

            builder.Services
                .AddApplicationServices()
                .AddInfrastructureServices(builder.Configuration)
                .AddAuthServices()
                .AddWebServices()
                .AddAiServices(builder.Configuration);

            var app = builder.Build();

            static string FirstConfigKey(IConfiguration config, params string[] keys)
            {
                foreach (var key in keys)
                {
                    var value = config[key];
                    if (!string.IsNullOrWhiteSpace(value))
                        return value.Trim();
                }
                return string.Empty;
            }

            var assistantKey = FirstConfigKey(
                app.Configuration,
                "Assistant:ApiKey",
                "OpenAI:ApiKey",
                "OpenRouter:ApiKey");
            var assistantBase = app.Configuration["Assistant:BaseUrl"] ?? "https://api.groq.com/openai/v1";
            var assistantModel = app.Configuration["Assistant:Model"] ?? "llama-3.3-70b-versatile";
            if (string.IsNullOrWhiteSpace(assistantKey))
                Log.Warning("AI assistant API key is not configured. Tool-only fallback will be used.");
            else
            {
                var provider = assistantBase.Contains("groq.com", StringComparison.OrdinalIgnoreCase) ? "Groq"
                    : assistantBase.Contains("openrouter", StringComparison.OrdinalIgnoreCase) ? "OpenRouter"
                    : "Custom";
                Log.Information("AI assistant: {Provider} model {Model}", provider, assistantModel);
            }

            app.UseExceptionHandler("/Home/Error");

            if (!app.Environment.IsDevelopment())
            {
                app.UseHsts();
            }

            app.UseStaticFiles();
            app.UseRouting();
            app.UseSession();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<RentalCarContext>();
                db.Database.Migrate();
            }

            IdentitySeedData.SeedAsync(app.Services).GetAwaiter().GetResult();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            try
            {
                app.Run();
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}
