using ECommerce.Application.Catalog;
using ECommerce.Application.Baskets;
using ECommerce.Application.Persistence;
using ECommerce.Infrastructure.Data;
using ECommerce.Infrastructure.Repositories;
using ECommerce.Infrastructure.Identity;
using ECommerce.Application.Orders;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using ECommerce.Application.Payments;
using ECommerce.Infrastructure.Payments;
using Microsoft.Extensions.Options;

namespace ECommerce.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");
        }

        services.AddDbContext<StoreDbContext>(options => options.UseSqlServer(connectionString));
        services.AddDbContext<IdentityDbContext>(options => options.UseSqlServer(connectionString));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<IdentityDbContext>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IProductCatalogMapper, ProductCatalogMapper>();
        services.AddScoped<IProductCatalogService, ProductCatalogService>();
        var redisConnection = configuration.GetConnectionString("Redis") ?? configuration["Redis:ConnectionString"] ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnection));
        services.AddSingleton<BasketOptions>(_ =>
        {
            var configuredDays = configuration[$"{BasketOptions.SectionName}:TimeToLiveDays"];
            var options = new BasketOptions();
            if (configuredDays is not null)
            {
                if (!int.TryParse(configuredDays, out var days))
                {
                    throw new InvalidOperationException("Basket:TimeToLiveDays must be a positive integer.");
                }
                options.TimeToLiveDays = days;
            }
            if (options.TimeToLiveDays < 1)
            {
                throw new InvalidOperationException("Basket:TimeToLiveDays must be at least one.");
            }
            return options;
        });
        services.AddScoped<IBasketRepository, RedisBasketRepository>();
        services.AddScoped<IBasketService, BasketService>();
        services.AddScoped<IOrderService, OrderService>();
        services.Configure<StripeSettings>(options =>
        {
            options.SecretKey = configuration[$"{StripeSettings.SectionName}:SecretKey"] ?? string.Empty;
            options.WebhookSecret = configuration[$"{StripeSettings.SectionName}:WebhookSecret"] ?? string.Empty;
            options.Currency = configuration[$"{StripeSettings.SectionName}:Currency"] ?? "usd";
        });
        services.AddSingleton(new HttpClient());
        services.AddScoped<IPaymentGateway>(provider => new StripePaymentGateway(
            provider.GetRequiredService<HttpClient>(), new StripeSettings
            {
                SecretKey = configuration[$"{StripeSettings.SectionName}:SecretKey"] ?? string.Empty,
                WebhookSecret = configuration[$"{StripeSettings.SectionName}:WebhookSecret"] ?? string.Empty,
                Currency = configuration[$"{StripeSettings.SectionName}:Currency"] ?? "usd"
            }));
        services.Configure<CatalogImageOptions>(options =>
            options.PublicBaseUrl = configuration[$"{CatalogImageOptions.SectionName}:PublicBaseUrl"] ?? options.PublicBaseUrl);
        return services;
    }
}
