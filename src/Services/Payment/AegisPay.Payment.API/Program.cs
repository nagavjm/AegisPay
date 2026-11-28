using AegisPay.BuildingBlocks.Observability;
using AegisPay.Payment.API.Endpoints;
using AegisPay.Payment.Application;
using AegisPay.Payment.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAegisPayObservability("AegisPay.Payment.API");
builder.Services.AddPaymentApplication();
builder.Services.AddPaymentInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.MapAegisPayHealthChecks();
app.MapPaymentEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Payment.API", status = "Running" }));

app.Run();
