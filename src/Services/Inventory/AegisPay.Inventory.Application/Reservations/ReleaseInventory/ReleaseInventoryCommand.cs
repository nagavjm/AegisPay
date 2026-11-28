using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Inventory.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Inventory.Application.Reservations.ReleaseInventory;

public sealed record ReleaseInventoryCommand(Guid OrderId) : IRequest<Result>;

public sealed class ReleaseInventoryCommandValidator : AbstractValidator<ReleaseInventoryCommand>
{
    public ReleaseInventoryCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}

public sealed class ReleaseInventoryCommandHandler(
    IInventoryRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<ReleaseInventoryCommand, Result>
{
    public async Task<Result> Handle(ReleaseInventoryCommand request, CancellationToken cancellationToken)
    {
        var reservations = await repository.GetReservationsByOrderIdAsync(request.OrderId, cancellationToken);
        if (reservations.Count == 0)
        {
            return Result.Failure(new Error("RESERVATIONS_NOT_FOUND", $"No reservations found for Order '{request.OrderId}'."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var reservation in reservations.Where(r => r.Status == ReservationStatus.Reserved))
        {
            var product = await repository.GetProductByIdAsync(reservation.ProductId, cancellationToken)
                ?? throw new NotFoundException(nameof(ProductStock), reservation.ProductId);

            var releaseResult = product.Release(reservation, utcNow);
            if (releaseResult.IsFailure)
            {
                return releaseResult;
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
