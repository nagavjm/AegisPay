using AegisPay.BuildingBlocks.Observability;
using AegisPay.Inventory.API.Endpoints;
using AegisPay.Inventory.Application;
using AegisPay.Inventory.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAegisPayObservability("AegisPay.Inventory.API");
builder.Services.AddInventoryApplication();
builder.Services.AddInventoryInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.MapAegisPayHealthChecks();
app.MapInventoryEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Inventory.API", status = "Running" }));

app.Run();
