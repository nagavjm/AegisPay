namespace AegisPay.Cart.Domain;

public interface ICartRepository
{
    Task<Cart?> GetActiveByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<Cart?> GetByIdAsync(Guid cartId, CancellationToken cancellationToken = default);
    Task AddAsync(Cart cart, CancellationToken cancellationToken = default);
}
