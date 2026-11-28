using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Inventory.Domain;
using MediatR;

namespace AegisPay.Inventory.Application.Products.GetProductStock;

public sealed record GetProductStockQuery(Guid ProductId) : IRequest<ProductStockResponse>;

public sealed class GetProductStockQueryHandler(IInventoryRepository repository)
    : IRequestHandler<GetProductStockQuery, ProductStockResponse>
{
    public async Task<ProductStockResponse> Handle(GetProductStockQuery request, CancellationToken cancellationToken)
    {
        var product = await repository.GetProductByIdReadOnlyAsync(request.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(ProductStock), request.ProductId);

        return ProductStockResponse.FromDomain(product);
    }
}
