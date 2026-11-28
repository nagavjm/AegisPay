using AegisPay.BuildingBlocks.Observability;
using AegisPay.BuildingBlocks.Security;
using AegisPay.Product.API.Endpoints;
using AegisPay.Product.Application;
using AegisPay.Product.Infrastructure;
using AegisPay.Product.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddAegisPayKeyVault(builder.Configuration);
builder.Services.AddAegisPayObservability("AegisPay.Product.API");
builder.Services.AddAegisPaySecurity(builder.Configuration);
builder.Services.AddProductApplication();
builder.Services.AddProductInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ProductDbContext>();
    await db.Database.EnsureCreatedAsync();
    var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();
    await ProductDbSeeder.SeedAsync(db, timeProvider);
}

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapAegisPayHealthChecks();
app.MapProductEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Product.API", status = "Running" }));

app.Run();
