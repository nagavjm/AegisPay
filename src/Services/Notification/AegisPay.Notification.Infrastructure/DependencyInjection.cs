using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Notification.Application.Abstractions;
using AegisPay.Notification.Domain;
using AegisPay.Notification.Infrastructure.Messaging;
using AegisPay.Notification.Infrastructure.Persistence;
using AegisPay.Notification.Infrastructure.Workers;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.Notification.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<INotificationQueue, InMemoryNotificationQueue>();
        services.AddSingleton<INotificationSender, SimulatedNotificationSender>();

        var connectionString = configuration.GetConnectionString("NotificationDb");

        services.AddDbContext<NotificationDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
        });

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<NotificationDbContext>());
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<NotificationInboxProcessor>();
        services.AddHostedService<NotificationDispatcherWorker>();

        var sbConnectionString = configuration["ServiceBus:ConnectionString"];
        if (!string.IsNullOrWhiteSpace(sbConnectionString))
        {
            services.AddSingleton(_ => new ServiceBusClient(sbConnectionString));
            services.AddHostedService<NotificationServiceBusConsumer>();
        }

        return services;
    }
}
