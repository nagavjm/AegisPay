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

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AegisPay.Inventory.Infrastructure.Persistence.InventoryDbContext>();
    await db.Database.EnsureCreatedAsync();
    await AegisPay.Inventory.Infrastructure.Persistence.InventoryDbSeeder.SeedAsync(db);
}

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapAegisPayHealthChecks();
app.MapInventoryEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Inventory.API", status = "Running" }));

app.Run();
