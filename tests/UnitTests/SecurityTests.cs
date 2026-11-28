using System.Security.Claims;
using AegisPay.BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.UnitTests;

public sealed class SecurityTests
{
    [Fact]
    public async Task AuthorizationPolicies_EnforceCustomerAndAdminRoles()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Jwt:Audience"] = "api://aegispay"
            })
            .Build();

        services.AddAegisPaySecurity(config);
        using var sp = services.BuildServiceProvider();
        var authService = sp.GetRequiredService<IAuthorizationService>();

        var customerUser = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "user-1"),
            new Claim("roles", SecurityConstants.Roles.Customer)
        ], "Bearer", ClaimTypes.Name, "roles"));

        var adminUser = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "admin-1"),
            new Claim("roles", SecurityConstants.Roles.Admin)
        ], "Bearer", ClaimTypes.Name, "roles"));

        var customerCanAccessCustomer = await authService.AuthorizeAsync(customerUser, null, SecurityConstants.Policies.RequireCustomer);
        var customerCanAccessAdmin = await authService.AuthorizeAsync(customerUser, null, SecurityConstants.Policies.RequireAdmin);
        var adminCanAccessAdmin = await authService.AuthorizeAsync(adminUser, null, SecurityConstants.Policies.RequireAdmin);

        Assert.True(customerCanAccessCustomer.Succeeded);
        Assert.False(customerCanAccessAdmin.Succeeded);
        Assert.True(adminCanAccessAdmin.Succeeded);
    }

    [Fact]
    public void CurrentUserService_ExtractsUserIdAndRoles_FromHttpContext()
    {
        var services = new ServiceCollection();
        services.AddAegisPaySecurity(new ConfigurationBuilder().Build());
        using var sp = services.BuildServiceProvider();

        var accessor = sp.GetRequiredService<IHttpContextAccessor>();
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("oid", "entra-oid-999"),
                new Claim("preferred_username", "naga@aegispay.dev"),
                new Claim("roles", SecurityConstants.Roles.Admin)
            ], "Bearer", ClaimTypes.Name, "roles"))
        };

        var currentUser = sp.GetRequiredService<ICurrentUserService>();
        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal("entra-oid-999", currentUser.UserId);
        Assert.Equal("naga@aegispay.dev", currentUser.Email);
        Assert.True(currentUser.IsInRole(SecurityConstants.Roles.Admin));
    }
}
