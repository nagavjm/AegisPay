using AegisPay.Order.Application.Abstractions;
using MediatR;

namespace AegisPay.Order.Application.Checkout;

public sealed record ValidateCheckoutCommand(Guid CustomerId) : IRequest<CheckoutValidationResponse>;

public sealed class ValidateCheckoutCommandHandler(
    ICartServiceClient cartClient,
    IProductCatalogClient productClient,
    IInventoryServiceClient inventoryClient,
    TimeProvider timeProvider) : IRequestHandler<ValidateCheckoutCommand, CheckoutValidationResponse>
{
    public Task<CheckoutValidationResponse> Handle(ValidateCheckoutCommand request, CancellationToken cancellationToken) =>
        CheckoutValidator.ValidateAsync(
            request.CustomerId,
            cartClient,
            productClient,
            inventoryClient,
            timeProvider,
            cancellationToken);
}
