using AegisPay.Product.Domain;
using MediatR;

namespace AegisPay.Product.Application.Products.GetProductsByIds;

public sealed record GetProductsByIdsQuery(IReadOnlyCollection<Guid> Ids) : IRequest<IReadOnlyList<ProductResponse>>;

public sealed class GetProductsByIdsQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductsByIdsQuery, IReadOnlyList<ProductResponse>>
{
    public async Task<IReadOnlyList<ProductResponse>> Handle(
        GetProductsByIdsQuery request,
        CancellationToken cancellationToken)
    {
        if (request.Ids.Count == 0)
        {
            return [];
        }

        var products = await repository.GetByIdsAsync(request.Ids, cancellationToken);
        return products.Select(ProductResponse.FromDomain).ToList();
    }
}
