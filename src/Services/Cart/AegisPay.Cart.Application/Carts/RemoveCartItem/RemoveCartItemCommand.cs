using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Cart.Domain;
using MediatR;

namespace AegisPay.Cart.Application.Carts.RemoveCartItem;

public sealed record RemoveCartItemCommand(Guid CustomerId, Guid ProductId) : IRequest<CartResponse>;

public sealed class RemoveCartItemCommandHandler(
    ICartRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<RemoveCartItemCommand, CartResponse>
{
    public async Task<CartResponse> Handle(RemoveCartItemCommand request, CancellationToken cancellationToken)
    {
        var cart = await repository.GetActiveByCustomerIdAsync(request.CustomerId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Cart), request.CustomerId);

        cart.EnsureOwnership(request.CustomerId);
        cart.RemoveItem(request.ProductId, timeProvider.GetUtcNow().UtcDateTime);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return CartResponse.FromDomain(cart);
    }
}
