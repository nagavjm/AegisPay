using AegisPay.BuildingBlocks.Observability;
using AegisPay.BuildingBlocks.Security;
using AegisPay.Inventory.API.Endpoints;
using AegisPay.Inventory.Application;
using AegisPay.Inventory.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddAegisPayKeyVault(builder.Configuration);
builder.Services.AddAegisPayObservability("AegisPay.Inventory.API");
builder.Services.AddAegisPaySecurity(builder.Configuration);
builder.Services.AddInventoryApplication();
builder.Services.AddInventoryInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapAegisPayHealthChecks();
app.MapInventoryEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Inventory.API", status = "Running" }));

app.Run();
