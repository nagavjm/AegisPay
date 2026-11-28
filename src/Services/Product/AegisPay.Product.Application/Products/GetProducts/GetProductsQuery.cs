using AegisPay.Product.Domain;
using MediatR;

namespace AegisPay.Product.Application.Products.GetProducts;

public sealed record GetProductsQuery(
    string? Search = null,
    string? Category = null,
    string? SortBy = null,
    bool IncludeInactive = false,
    int Page = 1,
    int PageSize = 12) : IRequest<PagedProductResponse>;

public sealed class GetProductsQueryHandler(IProductRepository repository)
    : IRequestHandler<GetProductsQuery, PagedProductResponse>
{
    public async Task<PagedProductResponse> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var filter = new ProductQueryFilter(
            request.Search,
            request.Category,
            request.SortBy,
            ActiveOnly: !request.IncludeInactive,
            Page: page,
            PageSize: pageSize);

        var (items, totalCount) = await repository.ListAsync(filter, cancellationToken);
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedProductResponse(
            items.Select(ProductResponse.FromDomain).ToList(),
            totalCount,
            page,
            pageSize,
            totalPages);
    }
}
