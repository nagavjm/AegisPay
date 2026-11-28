using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Domain;
using MediatR;

namespace AegisPay.Order.Application.Orders.Saga;

public sealed record HandleInventoryReservedCommand(Guid OrderId) : IRequest<Result>;
public sealed record HandleInventoryFailedCommand(Guid OrderId, string Reason) : IRequest<Result>;
public sealed record HandlePaymentSucceededCommand(Guid OrderId) : IRequest<Result>;
public sealed record HandlePaymentFailedCommand(Guid OrderId, string Reason) : IRequest<Result>;

public sealed class OrderSagaCommandHandlers(
    IOrderRepository repository,
    IUnitOfWork unitOfWork) :
    IRequestHandler<HandleInventoryReservedCommand, Result>,
    IRequestHandler<HandleInventoryFailedCommand, Result>,
    IRequestHandler<HandlePaymentSucceededCommand, Result>,
    IRequestHandler<HandlePaymentFailedCommand, Result>
{
    public async Task<Result> Handle(HandleInventoryReservedCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Order), request.OrderId);

        if (order.Status != OrderStatus.Pending)
        {
            return Result.Success(); // Idempotent no-op
        }

        order.MarkInventoryReserved();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(HandleInventoryFailedCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Order), request.OrderId);

        if (order.Status is OrderStatus.Failed or OrderStatus.Cancelled)
        {
            return Result.Success();
        }

        order.MarkFailed(request.Reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(HandlePaymentSucceededCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Order), request.OrderId);

        if (order.Status == OrderStatus.Paid)
        {
            return Result.Success();
        }

        order.MarkPaid();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(HandlePaymentFailedCommand request, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Order), request.OrderId);

        if (order.Status is OrderStatus.Failed or OrderStatus.Cancelled)
        {
            return Result.Success();
        }

        order.MarkFailed(request.Reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
