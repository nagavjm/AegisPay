using AegisPay.BuildingBlocks.Observability;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAegisPayObservability("AegisPay.Inventory.API");

var app = builder.Build();
app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.MapAegisPayHealthChecks();
app.MapGet("/", () => Results.Ok(new { service = "AegisPay.Inventory.API", status = "Running" }));

app.Run();
