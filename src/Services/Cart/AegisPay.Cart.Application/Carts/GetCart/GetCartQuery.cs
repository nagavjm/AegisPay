using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Cart.Domain;
using MediatR;

namespace AegisPay.Cart.Application.Carts.GetCart;

public sealed record GetCartQuery(Guid CustomerId) : IRequest<CartResponse>;

public sealed class GetCartQueryHandler(
    ICartRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<GetCartQuery, CartResponse>
{
    public async Task<CartResponse> Handle(GetCartQuery request, CancellationToken cancellationToken)
    {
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
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return CartResponse.FromDomain(cart);
    }
}
