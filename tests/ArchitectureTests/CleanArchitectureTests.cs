namespace AegisPay.ArchitectureTests;

public sealed class CleanArchitectureTests
{
    [Fact]
    public void OrderDomain_ShouldNotReference_ApplicationOrInfrastructureOrApi()
    {
        var domainAssembly = typeof(Order.Domain.Order).Assembly;
        var referencedNames = domainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        Assert.DoesNotContain(referencedNames, n => n!.Contains("Order.Application"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("Order.Infrastructure"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("Order.API"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("EntityFrameworkCore"));
    }
}
