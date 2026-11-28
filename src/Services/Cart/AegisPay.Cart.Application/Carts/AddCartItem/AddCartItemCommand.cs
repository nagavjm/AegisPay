using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Cart.Application.Abstractions;
using AegisPay.Cart.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Cart.Application.Carts.AddCartItem;

public sealed record AddCartItemCommand(
    Guid CustomerId,
    Guid ProductId,
    int Quantity) : IRequest<CartResponse>;

public sealed class AddCartItemCommandValidator : AbstractValidator<AddCartItemCommand>
{
    public AddCartItemCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(1000);
    }
}

public sealed class AddCartItemCommandHandler(
    ICartRepository repository,
    IProductCatalogClient productCatalogClient,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<AddCartItemCommand, CartResponse>
{
    public async Task<CartResponse> Handle(AddCartItemCommand request, CancellationToken cancellationToken)
    {
        var product = await productCatalogClient.GetProductAsync(request.ProductId, cancellationToken)
            ?? throw new NotFoundException("Product", request.ProductId);

        if (!product.IsActive || !product.IsAvailable)
        {
            throw new DomainException("PRODUCT_UNAVAILABLE", $"Product '{product.Name}' is currently unavailable.");
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var cart = await repository.GetActiveByCustomerIdAsync(request.CustomerId, cancellationToken);

        if (cart is not null && cart.IsExpired(utcNow))
        {
            try
            {
                cart.EnsureActive(utcNow);
            }
            catch (DomainException)
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                cart = null;
            }
        }

        if (cart is null)
        {
            cart = Domain.Cart.Create(request.CustomerId, utcNow);
            await repository.AddAsync(cart, cancellationToken);
        }

        cart.EnsureOwnership(request.CustomerId);
        cart.AddOrIncrementItem(
            product.Id,
            product.Name,
            product.ImageUrl,
            product.Price,
            product.Currency,
            request.Quantity,
            utcNow);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return CartResponse.FromDomain(cart);
    }
}
