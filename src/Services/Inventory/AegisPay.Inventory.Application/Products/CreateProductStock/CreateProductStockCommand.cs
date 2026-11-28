using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Inventory.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Inventory.Application.Products.CreateProductStock;

public sealed record CreateProductStockCommand(
    string Sku,
    string Name,
    decimal UnitPrice,
    int InitialQuantity) : IRequest<ProductStockResponse>;

public sealed class CreateProductStockCommandValidator : AbstractValidator<CreateProductStockCommand>
{
    public CreateProductStockCommandValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.UnitPrice).GreaterThan(0);
        RuleFor(x => x.InitialQuantity).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateProductStockCommandHandler(
    IInventoryRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateProductStockCommand, ProductStockResponse>
{
    public async Task<ProductStockResponse> Handle(CreateProductStockCommand request, CancellationToken cancellationToken)
    {
        var product = ProductStock.Create(request.Sku, request.Name, request.UnitPrice, request.InitialQuantity);
        await repository.AddProductAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductStockResponse.FromDomain(product);
    }
}
