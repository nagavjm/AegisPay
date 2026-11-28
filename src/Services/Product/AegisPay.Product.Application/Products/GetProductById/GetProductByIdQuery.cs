using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Product.Domain;
using MediatR;

namespace AegisPay.Product.Application.Products.GetProductById;

public sealed record GetProductByIdQuery(Guid Id) : IRequest<ProductResponse>;

public sealed class GetProductByIdQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductByIdQuery, ProductResponse>
{
    public async Task<ProductResponse> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        var product = await repository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Product), request.Id);

        return ProductResponse.FromDomain(product);
    }
}
