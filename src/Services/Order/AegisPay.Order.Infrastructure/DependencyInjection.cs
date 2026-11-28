using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Order.Domain;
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
        }
        else
        {
            services.AddSingleton<IEventBusPublisher, NoOpEventBusPublisher>();
        }

        services.AddHostedService<OutboxPublisherWorker>();

        return services;
    }
}
