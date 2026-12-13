using ECommerce.Application.Catalog;
using ECommerce.Application.Persistence;
using ECommerce.Infrastructure.Data;
using ECommerce.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IProductCatalogMapper, ProductCatalogMapper>();
        services.AddScoped<IProductCatalogService, ProductCatalogService>();
        services.Configure<CatalogImageOptions>(options =>
            options.PublicBaseUrl = configuration[$"{CatalogImageOptions.SectionName}:PublicBaseUrl"] ?? options.PublicBaseUrl);
        return services;
    }
}
