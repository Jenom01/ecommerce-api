using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Contracts;

/// <summary>
/// One repository for every entity, instead of a class per entity.
/// Callers describe the query with a specification and the repository only runs it.
/// It lives in Domain so the Application layer depends on this interface, not on EF Core.
/// </summary>
public interface IGenericRepository<TEntity, TKey> where TEntity : BaseEntity<TKey>
{
    Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default);
    /// <summary>
    /// Runs a projecting specification and returns one DTO (or null). Only the needed columns are read.
    /// </summary>
    Task<TResult?> GetAsync<TResult>(ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default);

    /// <summary>
    /// Loads one entity, tracked by the unit of work, so changes made to it are saved by
    /// <see cref="IUnitOfWork.SaveChangesAsync"/>. We use it when we are going to change the entity.
    /// For reading, I prefer the projected <c>GetAsync</c>, which fetches only the needed columns.
    /// Unlike <see cref="GetByIdAsync"/>, it goes through a query, so the soft-delete filter applies
    /// and the specification can search by any property (for example a payment intent id).
    /// </summary>
    Task<TEntity?> GetEntityAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default);

    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<TResult>> GetAllAsync<TResult>(ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default);

    /// <summary>
    /// Returns one page and the total count. The specification must call <c>ApplyPaging</c>.
    /// </summary>
    Task<PagedResult<TEntity>> GetPagedAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default);
    Task<PagedResult<TResult>> GetPagedAsync<TResult>(ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default);

    /// <summary>
    /// Counts the rows that match the specification's criteria. Paging and ordering are ignored.
    /// </summary>
    Task<int> CountAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default);

    /// <summary>
    /// Add, Update and Delete only record the change. Nothing is written until
    /// <see cref="IUnitOfWork.SaveChangesAsync"/> is called.
    /// </summary>
    void Add(TEntity entity);
    void Update(TEntity entity);
    void Delete(TEntity entity);
}
