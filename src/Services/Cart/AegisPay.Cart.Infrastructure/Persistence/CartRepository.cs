using AegisPay.Cart.Domain;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Cart.Infrastructure.Persistence;

public sealed class CartRepository(CartDbContext dbContext) : ICartRepository
{
    public Task<Domain.Cart?> GetActiveByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        dbContext.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.CustomerId == customerId && c.Status == CartStatus.Active, cancellationToken);

    public Task<Domain.Cart?> GetByIdAsync(Guid cartId, CancellationToken cancellationToken = default) =>
        dbContext.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == cartId, cancellationToken);

    public async Task AddAsync(Domain.Cart cart, CancellationToken cancellationToken = default) =>
        await dbContext.Carts.AddAsync(cart, cancellationToken);
}
