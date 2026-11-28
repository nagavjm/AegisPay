using AegisPay.BuildingBlocks.Observability;
using AegisPay.BuildingBlocks.Security;
using AegisPay.Order.API.Endpoints;
using AegisPay.Order.Application;
using AegisPay.Order.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddAegisPayKeyVault(builder.Configuration);
builder.Services.AddAegisPayObservability("AegisPay.Order.API");
builder.Services.AddAegisPaySecurity(builder.Configuration);
builder.Services.AddOrderApplication();
builder.Services.AddOrderInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AegisPay.Order.Infrastructure.Persistence.OrderDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapAegisPayHealthChecks();
app.MapOrderEndpoints();
app.MapCheckoutEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Order.API", status = "Running" }));

app.Run();
