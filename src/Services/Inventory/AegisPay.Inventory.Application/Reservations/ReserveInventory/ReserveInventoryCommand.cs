using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Inventory.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Inventory.Application.Reservations.ReserveInventory;

public sealed record ReserveInventoryCommand(
    Guid OrderId,
    Guid ProductId,
    int Quantity) : IRequest<Result<Guid>>;

public sealed class ReserveInventoryCommandValidator : AbstractValidator<ReserveInventoryCommand>
{
    public ReserveInventoryCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class ReserveInventoryCommandHandler(
    IInventoryRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<ReserveInventoryCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(ReserveInventoryCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetProductByIdAsync(request.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(ProductStock), request.ProductId);

        var reserveResult = product.Reserve(
            request.OrderId,
            request.Quantity,
            timeProvider.GetUtcNow().UtcDateTime);

        if (reserveResult.IsFailure)
        {
            return Result.Failure<Guid>(reserveResult.Error);
        }

        await repository.AddReservationAsync(reserveResult.Value, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(reserveResult.Value.Id);
    }
}
