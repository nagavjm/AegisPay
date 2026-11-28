using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Product.Domain;
using AegisPay.Product.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.Product.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddProductInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "aegispay:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.AddScoped<ProductCacheInvalidationInterceptor>();

        var connectionString = configuration.GetConnectionString("ProductDb");

        services.AddDbContext<ProductDbContext>((sp, options) =>
        {
            var invalidator = sp.GetRequiredService<ProductCacheInvalidationInterceptor>();
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
            options.AddInterceptors(invalidator);
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ProductDbContext>());
        services.AddScoped<ProductRepository>();
        services.AddScoped<IProductRepository, CachedProductRepository>();

        return services;
    }
}
