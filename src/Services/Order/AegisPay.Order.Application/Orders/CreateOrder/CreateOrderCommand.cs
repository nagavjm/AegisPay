using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Order.Application.Orders.CreateOrder;

public sealed record CreateOrderItemRequest(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);

public sealed record CreateOrderCommand(
    Guid CustomerId,
    string Currency,
    IReadOnlyCollection<CreateOrderItemRequest> Items) : IRequest<OrderResponse>;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.ProductName).NotEmpty().MaximumLength(200);
            item.RuleFor(i => i.UnitPrice).GreaterThan(0);
            item.RuleFor(i => i.Quantity).GreaterThan(0).LessThanOrEqualTo(1000);
        });
    }
}

public sealed class CreateOrderCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<CreateOrderCommand, OrderResponse>
{
    public async Task<OrderResponse> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        var order = Domain.Order.Create(
            request.CustomerId,
            request.Currency,
            request.Items.Select(i => (i.ProductId, i.ProductName, i.UnitPrice, i.Quantity)),
            timeProvider.GetUtcNow().UtcDateTime);

        await orderRepository.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return OrderResponse.FromDomain(order);
    }
}
