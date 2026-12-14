using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Contracts;

/// <summary>
/// Groups repositories that share one <c>DbContext</c>, so one <c>SaveChangesAsync</c>
/// saves everything as a single transaction.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Gets the repository for an entity. Repositories are created on first use.
    /// </summary>
    IGenericRepository<TEntity, TKey> GetRepository<TEntity, TKey>()
        where TEntity : BaseEntity<TKey>;
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
