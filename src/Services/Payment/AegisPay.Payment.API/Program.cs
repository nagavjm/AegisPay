using AegisPay.BuildingBlocks.Observability;
using AegisPay.BuildingBlocks.Security;
using AegisPay.Payment.API.Endpoints;
using AegisPay.Payment.Application;
using AegisPay.Payment.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddAegisPayKeyVault(builder.Configuration);
builder.Services.AddAegisPayObservability("AegisPay.Payment.API");
builder.Services.AddAegisPaySecurity(builder.Configuration);
builder.Services.AddPaymentApplication();
builder.Services.AddPaymentInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AegisPay.Payment.Infrastructure.Persistence.PaymentDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapAegisPayHealthChecks();
app.MapPaymentEndpoints();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Payment.API", status = "Running" }));

app.Run();
