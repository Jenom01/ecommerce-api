using E_Commerce.Domain.Common;

namespace E_Commerce.Domain.Contracts
{
    public interface IGenericRepository<TEntity, TKey> where TEntity : BaseEntity<TKey>
    {
        Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default);
        Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken ct = default);
        Task<TResult?> GetAsync<TResult>(ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default);
        Task<IReadOnlyList<TResult>> GetAllAsync<TResult>(ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default);
        Task<PagedResult<TEntity>> GetPagedAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default);
        Task<PagedResult<TResult>> GetPagedAsync<TResult>(ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default);
        Task<int> CountAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default);
        void Add(TEntity entity);
        void Update(TEntity entity);
        void Delete(TEntity entity);
    }
}
