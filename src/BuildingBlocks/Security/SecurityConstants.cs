namespace AegisPay.BuildingBlocks.Security;

public static class SecurityConstants
{
    public static class Roles
    {
        public const string Customer = "Customer";
        public const string Admin = "Admin";
    }

    public static class Policies
    {
        public const string RequireCustomer = "RequireCustomer";
        public const string RequireAdmin = "RequireAdmin";
    }
}

public sealed class JwtOptions
{
    public const string SectionName = "Authentication:Jwt";
    public string Authority { get; set; } = string.Empty;
    public string Audience { get; set; } = "api://aegispay";
    public bool RequireHttpsMetadata { get; set; } = true;
}
