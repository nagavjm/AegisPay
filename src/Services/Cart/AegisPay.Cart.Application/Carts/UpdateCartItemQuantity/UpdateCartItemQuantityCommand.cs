using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Cart.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Cart.Application.Carts.UpdateCartItemQuantity;

public sealed record UpdateCartItemQuantityCommand(
    Guid CustomerId,
    Guid ProductId,
    int Quantity) : IRequest<CartResponse>;

public sealed class UpdateCartItemQuantityCommandValidator : AbstractValidator<UpdateCartItemQuantityCommand>
{
    public UpdateCartItemQuantityCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).LessThanOrEqualTo(1000);
    }
}

public sealed class UpdateCartItemQuantityCommandHandler(
    ICartRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<UpdateCartItemQuantityCommand, CartResponse>
{
    public async Task<CartResponse> Handle(UpdateCartItemQuantityCommand request, CancellationToken cancellationToken)
    {
        var cart = await repository.GetActiveByCustomerIdAsync(request.CustomerId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Cart), request.CustomerId);

        cart.EnsureOwnership(request.CustomerId);
        cart.UpdateItemQuantity(request.ProductId, request.Quantity, timeProvider.GetUtcNow().UtcDateTime);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return CartResponse.FromDomain(cart);
    }
}
