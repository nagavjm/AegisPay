using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Order.Application.Abstractions;
using AegisPay.Order.Domain;
using AegisPay.Order.Infrastructure.Clients;
using AegisPay.Order.Infrastructure.Messaging;
using AegisPay.Order.Infrastructure.Persistence;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.Order.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditingInterceptor>();
        services.AddScoped<OutboxSaveChangesInterceptor>();

        var connectionString = configuration.GetConnectionString("OrderDb");

        services.AddDbContext<OrderDbContext>((sp, options) =>
        {
            var auditing = sp.GetRequiredService<AuditingInterceptor>();
            var outbox = sp.GetRequiredService<OutboxSaveChangesInterceptor>();

            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });

            options.AddInterceptors(auditing, outbox);
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<OrderDbContext>());
        services.AddScoped<IOrderRepository, OrderRepository>();

        var sbConnectionString = configuration["ServiceBus:ConnectionString"];
        if (!string.IsNullOrWhiteSpace(sbConnectionString))
        {
            services.AddSingleton(_ => new ServiceBusClient(sbConnectionString));
            services.AddSingleton<IEventBusPublisher, ServiceBusEventBusPublisher>();
            services.AddScoped<OrderSagaInboxProcessor>();
            services.AddHostedService<OrderInventoryEventsConsumer>();
            services.AddHostedService<OrderPaymentEventsConsumer>();
        }
        else
        {
            services.AddSingleton<IEventBusPublisher, NoOpEventBusPublisher>();
        }

        services.AddHostedService<OutboxPublisherWorker>();

        services.AddHttpClient<ICartServiceClient, HttpCartServiceClient>(c =>
            c.BaseAddress = new Uri(configuration["Services:CartApiUrl"] ?? "http://cart-service:8080"))
            .AddStandardResilienceHandler();
        services.AddHttpClient<IProductCatalogClient, HttpProductCatalogClient>(c =>
            c.BaseAddress = new Uri(configuration["Services:ProductApiUrl"] ?? "http://product-service:8080"))
            .AddStandardResilienceHandler();
        services.AddHttpClient<IInventoryServiceClient, HttpInventoryServiceClient>(c =>
            c.BaseAddress = new Uri(configuration["Services:InventoryApiUrl"] ?? "http://inventory-service:8080"))
            .AddStandardResilienceHandler();
        services.AddHttpClient<IPaymentServiceClient, HttpPaymentServiceClient>(c =>
            c.BaseAddress = new Uri(configuration["Services:PaymentApiUrl"] ?? "http://payment-service:8080"))
            .AddStandardResilienceHandler();

        return services;
    }
}
