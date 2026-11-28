using AegisPay.BuildingBlocks.Observability;
using AegisPay.Order.API.Endpoints;
using AegisPay.Order.Application;
using AegisPay.Order.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAegisPayObservability("AegisPay.Order.API");
builder.Services.AddOrderApplication();
builder.Services.AddOrderInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.MapAegisPayHealthChecks();
app.MapOrderEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Order.API", status = "Running" }));

app.Run();
