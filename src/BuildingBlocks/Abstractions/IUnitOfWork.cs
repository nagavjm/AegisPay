namespace AegisPay.BuildingBlocks.Abstractions;

/// <summary>
/// Abstraction for committing transactional changes across a microservice's DbContext.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
