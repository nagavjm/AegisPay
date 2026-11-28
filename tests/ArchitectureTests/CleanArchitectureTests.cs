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

    [Fact]
    public void ProductDomain_ShouldNotReference_ApplicationOrInfrastructureOrApi()
    {
        var domainAssembly = typeof(Product.Domain.Product).Assembly;
        var referencedNames = domainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        Assert.DoesNotContain(referencedNames, n => n!.Contains("Product.Application"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("Product.Infrastructure"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("Product.API"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("EntityFrameworkCore"));
    }

    [Fact]
    public void CartDomain_ShouldNotReference_ApplicationOrInfrastructureOrApi()
    {
        var domainAssembly = typeof(Cart.Domain.Cart).Assembly;
        var referencedNames = domainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        Assert.DoesNotContain(referencedNames, n => n!.Contains("Cart.Application"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("Cart.Infrastructure"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("Cart.API"));
        Assert.DoesNotContain(referencedNames, n => n!.Contains("EntityFrameworkCore"));
    }
}
