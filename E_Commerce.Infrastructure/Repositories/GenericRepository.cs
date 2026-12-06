using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Repositories
{
    internal class GenericRepository<TEntity, TKey>(StoreDbContext dbContext)
        : IGenericRepository<TEntity, TKey> where TEntity : BaseEntity<TKey>
    {
        protected readonly DbSet<TEntity> _dbSet = dbContext.Set<TEntity>();

        public async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default)
            => await _dbSet.FindAsync([id!], ct);

        public async Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken ct = default)
            => await _dbSet.AsNoTracking().ToListAsync(ct);

        public Task<TResult?> GetAsync<TResult>(
            ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default)
                => SpecificationEvaluator.ApplyProjected(_dbSet, spec).FirstOrDefaultAsync(ct);

        public async Task<IReadOnlyList<TResult>> GetAllAsync<TResult>(
            ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default)
                => await SpecificationEvaluator.ApplyProjected(_dbSet, spec).ToListAsync(ct);

        public Task<PagedResult<TEntity>> GetPagedAsync(
            ISpecification<TEntity, TKey> spec, CancellationToken ct = default)
                => ToPagedResultAsync(spec, SpecificationEvaluator.Apply(_dbSet.AsNoTracking(), spec), ct);

        public Task<PagedResult<TResult>> GetPagedAsync<TResult>(
            ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default)
                => ToPagedResultAsync(spec, SpecificationEvaluator.ApplyProjected(_dbSet, spec), ct);

        public Task<int> CountAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default)
            => SpecificationEvaluator.ApplyCriteria(_dbSet, spec).CountAsync(ct);

        public void Add(TEntity entity)
            => _dbSet.Add(entity);

        public void Update(TEntity entity)
            => _dbSet.Update(entity);

        public void Delete(TEntity entity)
            => _dbSet.Remove(entity);

        private async Task<PagedResult<TItem>> ToPagedResultAsync<TItem>(
            ISpecification<TEntity, TKey> spec, IQueryable<TItem> itemsQuery, CancellationToken ct)
        {
            if (spec.Skip is not { } skip || spec.Take is not { } take)
                throw new InvalidOperationException("Paged queries need a specification that calls ApplyPaging.");

            var totalCount = await CountAsync(spec, ct);
            var items = await itemsQuery.ToListAsync(ct);

            return new PagedResult<TItem>(items, skip / take + 1, take, totalCount);
        }
    }
}
