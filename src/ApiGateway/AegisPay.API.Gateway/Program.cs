using AegisPay.BuildingBlocks.Observability;
using AegisPay.BuildingBlocks.Security;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddAegisPayKeyVault(builder.Configuration)
    .AddJsonFile("ocelot.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

builder.Services.AddAegisPayObservability("AegisPay.API.Gateway");
builder.Services.AddAegisPaySecurity(builder.Configuration);
builder.Services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler());
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:4200", "http://localhost:4201")
              .AllowAnyHeader()
              .AllowAnyMethod());
});
builder.Services.AddOcelot(builder.Configuration);

var app = builder.Build();

app.UseAegisPayCorrelationId();
app.UseExceptionHandler();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapAegisPayHealthChecks();

app.MapGet("/", () => Results.Ok(new
{
    service = "AegisPay.API.Gateway",
    status = "Running",
    environment = app.Environment.EnvironmentName
}));

await app.UseOcelot();

app.Run();
