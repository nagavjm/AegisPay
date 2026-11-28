using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Payment.Application.Abstractions;
using AegisPay.Payment.Domain;
using AegisPay.Payment.Infrastructure.Gateways;
using AegisPay.Payment.Infrastructure.Messaging;
using AegisPay.Payment.Infrastructure.Persistence;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.Payment.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<PaymentOutboxSaveChangesInterceptor>();

        var connectionString = configuration.GetConnectionString("PaymentDb");

        services.AddDbContext<PaymentDbContext>((sp, options) =>
        {
            var outbox = sp.GetRequiredService<PaymentOutboxSaveChangesInterceptor>();
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
            options.AddInterceptors(outbox);
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<PaymentDbContext>());
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddSingleton<IPaymentGatewayClient, SimulatedPaymentGatewayClient>();
        services.AddScoped<PaymentInboxProcessor>();

        var sbConnectionString = configuration["ServiceBus:ConnectionString"];
        if (!string.IsNullOrWhiteSpace(sbConnectionString))
        {
            services.AddSingleton(_ => new ServiceBusClient(sbConnectionString));
            services.AddSingleton<IEventBusPublisher, PaymentServiceBusEventBusPublisher>();
            services.AddHostedService<PaymentServiceBusConsumer>();
        }
        else
        {
            services.AddSingleton<IEventBusPublisher, NoOpPaymentEventBusPublisher>();
        }

        services.AddHostedService<PaymentOutboxPublisherWorker>();

        return services;
    }
}
