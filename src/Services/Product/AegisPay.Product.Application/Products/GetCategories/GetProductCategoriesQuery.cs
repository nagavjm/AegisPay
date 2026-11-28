using AegisPay.Product.Domain;
using MediatR;

namespace AegisPay.Product.Application.Products.GetCategories;

public sealed record GetProductCategoriesQuery : IRequest<IReadOnlyList<string>>;

public sealed class GetProductCategoriesQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductCategoriesQuery, IReadOnlyList<string>>
{
    public Task<IReadOnlyList<string>> Handle(GetProductCategoriesQuery request, CancellationToken cancellationToken) =>
        repository.GetCategoriesAsync(cancellationToken);
}
