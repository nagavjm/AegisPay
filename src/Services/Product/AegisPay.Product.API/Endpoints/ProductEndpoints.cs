using AegisPay.Product.Application.Products.Activation;
using AegisPay.Product.Application.Products.CreateProduct;
using AegisPay.Product.Application.Products.GetCategories;
using AegisPay.Product.Application.Products.GetProductById;
using AegisPay.Product.Application.Products.GetProducts;
using AegisPay.Product.Application.Products.GetProductsByIds;
using AegisPay.Product.Application.Products.UpdateProduct;
using MediatR;

namespace AegisPay.Product.API.Endpoints;

public sealed record BatchProductsRequest(IReadOnlyCollection<Guid> Ids);

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/products").WithTags("Products");

        group.MapGet("/", async (
            string? search,
            string? category,
            string? sort,
            bool? includeInactive,
            int? page,
            int? pageSize,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetProductsQuery(
                search,
                category,
                sort,
                includeInactive ?? false,
                page ?? 1,
                pageSize ?? 12), ct);

            return Results.Ok(result);
        });

        group.MapGet("/categories", async (ISender sender, CancellationToken ct) =>
        {
            var categories = await sender.Send(new GetProductCategoriesQuery(), ct);
            return Results.Ok(categories);
        });

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var product = await sender.Send(new GetProductByIdQuery(id), ct);
            return Results.Ok(product);
        });

        group.MapPost("/batch", async (BatchProductsRequest request, ISender sender, CancellationToken ct) =>
        {
            var products = await sender.Send(new GetProductsByIdsQuery(request.Ids), ct);
            return Results.Ok(products);
        });

        group.MapPost("/", async (CreateProductCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return Results.Created($"/products/{created.Id}", created);
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateProductCommand command, ISender sender, CancellationToken ct) =>
        {
            var updated = await sender.Send(command with { Id = id }, ct);
            return Results.Ok(updated);
        });

        group.MapPost("/{id:guid}/activate", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ActivateProductCommand(id), ct);
            return result.IsSuccess ? Results.NoContent() : Results.BadRequest(result.Error);
        });

        group.MapPost("/{id:guid}/deactivate", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DeactivateProductCommand(id), ct);
            return result.IsSuccess ? Results.NoContent() : Results.BadRequest(result.Error);
        });

        return app;
    }
}
