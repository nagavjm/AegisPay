using AegisPay.BuildingBlocks.Observability;
using AegisPay.BuildingBlocks.Security;
using AegisPay.Notification.API.Endpoints;
using AegisPay.Notification.Application;
using AegisPay.Notification.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddAegisPayKeyVault(builder.Configuration);
builder.Services.AddAegisPayObservability("AegisPay.Notification.API");
builder.Services.AddAegisPaySecurity(builder.Configuration);
builder.Services.AddNotificationApplication();
builder.Services.AddNotificationInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapAegisPayHealthChecks();
app.MapNotificationEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Notification.API", status = "Running" }));

app.Run();
