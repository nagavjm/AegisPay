using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Cart.Domain;
using MediatR;

namespace AegisPay.Cart.Application.Carts.ClearCart;

public sealed record ClearCartCommand(Guid CustomerId) : IRequest<Result>;

public sealed class ClearCartCommandHandler(
    ICartRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<ClearCartCommand, Result>
{
    public async Task<Result> Handle(ClearCartCommand request, CancellationToken cancellationToken)
    {
        var cart = await repository.GetActiveByCustomerIdAsync(request.CustomerId, cancellationToken);
        if (cart is null)
        {
            return Result.Success(); // Idempotent no-op if already cleared
        }

        cart.EnsureOwnership(request.CustomerId);
        cart.Clear(timeProvider.GetUtcNow().UtcDateTime);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
