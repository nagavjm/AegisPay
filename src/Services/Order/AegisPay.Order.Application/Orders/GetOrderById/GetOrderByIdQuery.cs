using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Domain;
using MediatR;

namespace AegisPay.Order.Application.Orders.GetOrderById;

public sealed record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderResponse>;

public sealed class GetOrderByIdQueryHandler(IOrderRepository orderRepository)
    : IRequestHandler<GetOrderByIdQuery, OrderResponse>
{
    public async Task<OrderResponse> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdReadOnlyAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Order), request.OrderId);

        return OrderResponse.FromDomain(order);
    }
}
