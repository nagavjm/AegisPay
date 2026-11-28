using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Inventory.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Inventory.Application.Products.RestockProduct;

public sealed record RestockProductCommand(
    Guid ProductId,
    int Quantity,
    string? Sku = null,
    string? Name = null,
    decimal? UnitPrice = null) : IRequest<ProductStockResponse>;

public sealed class RestockProductCommandValidator : AbstractValidator<RestockProductCommand>
{
    public RestockProductCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(100000);
    }
}

public sealed class RestockProductCommandHandler(
    IInventoryRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<RestockProductCommand, ProductStockResponse>
{
    public async Task<ProductStockResponse> Handle(RestockProductCommand request, CancellationToken cancellationToken)
    {
        var stock = await repository.GetProductByIdAsync(request.ProductId, cancellationToken);
        if (stock is null)
        {
            var sku = string.IsNullOrWhiteSpace(request.Sku) ? $"SKU-{request.ProductId.ToString("N")[..8]}" : request.Sku;
            var name = string.IsNullOrWhiteSpace(request.Name) ? "Catalog Product" : request.Name;
            var price = request.UnitPrice is > 0 ? request.UnitPrice.Value : 1m;

            stock = ProductStock.CreateForProduct(request.ProductId, sku, name, price, request.Quantity);
            await repository.AddProductAsync(stock, cancellationToken);
        }
        else
        {
            stock.Restock(request.Quantity);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ProductStockResponse.FromDomain(stock);
    }
}
