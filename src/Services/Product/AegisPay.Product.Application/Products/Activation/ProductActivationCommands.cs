using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Product.Domain;
using MediatR;

namespace AegisPay.Product.Application.Products.Activation;

public sealed record ActivateProductCommand(Guid Id) : IRequest<Result>;
public sealed record DeactivateProductCommand(Guid Id) : IRequest<Result>;

public sealed class ProductActivationCommandHandlers(
    IProductRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) :
    IRequestHandler<ActivateProductCommand, Result>,
    IRequestHandler<DeactivateProductCommand, Result>
{
    public async Task<Result> Handle(ActivateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Product), request.Id);

        product.Activate(timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(DeactivateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Product), request.Id);

        product.Deactivate(timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
