using AegisPay.BuildingBlocks.Observability;
using AegisPay.Notification.API.Endpoints;
using AegisPay.Notification.Application;
using AegisPay.Notification.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAegisPayObservability("AegisPay.Notification.API");
builder.Services.AddNotificationApplication();
builder.Services.AddNotificationInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.MapAegisPayHealthChecks();
app.MapNotificationEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Notification.API", status = "Running" }));

app.Run();
