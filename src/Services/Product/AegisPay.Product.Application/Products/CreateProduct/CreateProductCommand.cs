using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Product.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Product.Application.Products.CreateProduct;

public sealed record CreateProductCommand(
    string Sku,
    string Name,
    string Description,
    string Category,
    decimal Price,
    string Currency = "USD",
    string ImageUrl = "",
    bool IsAvailable = true) : IRequest<ProductResponse>;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Price).GreaterThan(0);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
    }
}

public sealed class CreateProductCommandHandler(
    IProductRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<CreateProductCommand, ProductResponse>
{
    public async Task<ProductResponse> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var existing = await repository.GetBySkuAsync(request.Sku, cancellationToken);
        if (existing is not null)
        {
            throw new DomainException("PRODUCT_DUPLICATE_SKU", $"A product with SKU '{request.Sku}' already exists.");
        }

        var product = Domain.Product.Create(
            request.Sku,
            request.Name,
            request.Description,
            request.Category,
            request.Price,
            request.Currency,
            request.ImageUrl,
            request.IsAvailable,
            timeProvider.GetUtcNow().UtcDateTime);

        await repository.AddAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ProductResponse.FromDomain(product);
    }
}
