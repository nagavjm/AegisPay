using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Cart.Application.Abstractions;
using AegisPay.Cart.Domain;
using AegisPay.Cart.Infrastructure.Clients;
using AegisPay.Cart.Infrastructure.Messaging;
using AegisPay.Cart.Infrastructure.Persistence;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.Cart.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCartInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        var connectionString = configuration.GetConnectionString("CartDb");

        services.AddDbContext<CartDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CartDbContext>());
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<CartInboxProcessor>();

        var sbConnectionString = configuration["ServiceBus:ConnectionString"];
        if (!string.IsNullOrWhiteSpace(sbConnectionString))
        {
            services.AddSingleton(_ => new ServiceBusClient(sbConnectionString));
            services.AddHostedService<CartServiceBusConsumer>();
        }

        var productApiUrl = configuration["Services:ProductApiUrl"] ?? "http://product-service:8080";
        services.AddHttpClient<IProductCatalogClient, HttpProductCatalogClient>(client =>
        {
            client.BaseAddress = new Uri(productApiUrl);
            client.Timeout = TimeSpan.FromSeconds(10);
        }).AddStandardResilienceHandler();

        return services;
    }
}
