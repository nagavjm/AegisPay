using Azure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace AegisPay.BuildingBlocks.Security;

public static class SecurityExtensions
{
    public static IServiceCollection AddAegisPaySecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtOptions = new JwtOptions();
        configuration.GetSection(JwtOptions.SectionName).Bind(jwtOptions);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, HttpContextCurrentUserService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                if (!string.IsNullOrWhiteSpace(jwtOptions.Authority))
                {
                    options.Authority = jwtOptions.Authority;
                }

                options.Audience = jwtOptions.Audience;
                options.RequireHttpsMetadata = jwtOptions.RequireHttpsMetadata;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = !string.IsNullOrWhiteSpace(jwtOptions.Authority),
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    RoleClaimType = "roles"
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(SecurityConstants.Policies.RequireCustomer, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(SecurityConstants.Roles.Customer, SecurityConstants.Roles.Admin))
            .AddPolicy(SecurityConstants.Policies.RequireAdmin, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(SecurityConstants.Roles.Admin));

        return services;
    }

    /// <summary>
    /// Integrates Azure Key Vault using AKS Workload Identity (DefaultAzureCredential) when KeyVault:VaultUri is set.
    /// </summary>
    public static IConfigurationBuilder AddAegisPayKeyVault(
        this IConfigurationBuilder configurationBuilder,
        IConfiguration configuration)
    {
        var vaultUri = configuration["KeyVault:VaultUri"];
        if (!string.IsNullOrWhiteSpace(vaultUri) && Uri.TryCreate(vaultUri, UriKind.Absolute, out var uri))
        {
            configurationBuilder.AddAzureKeyVault(uri, new DefaultAzureCredential());
        }

        return configurationBuilder;
    }
}
