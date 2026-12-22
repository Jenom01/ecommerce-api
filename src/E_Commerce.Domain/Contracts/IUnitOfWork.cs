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

    /// <summary>
    /// Saves every pending change in one transaction.
    /// </summary>
    /// <exception cref="UniqueConstraintViolationException">
    /// A unique index rejected the write, for example two identical requests saved the same order key.
    /// </exception>
    /// <exception cref="ConcurrencyConflictException">
    /// The same row was changed by someone else after it was loaded. Nothing was saved.
    /// </exception>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
