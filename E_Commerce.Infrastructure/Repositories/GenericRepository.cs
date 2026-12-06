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

        public Task<TEntity?> GetAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default)
            => SpecificationEvaluator.Apply(_dbSet.AsNoTracking(), spec).FirstOrDefaultAsync(ct);

        public async Task<IEnumerable<TEntity>> GetAllAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default)
            => await SpecificationEvaluator.Apply(_dbSet.AsNoTracking(), spec).ToListAsync(ct);

        public Task<int> CountAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default)
            => SpecificationEvaluator.ApplyCriteria(_dbSet, spec).CountAsync(ct);

        public async Task<PagedResult<TEntity>> GetPagedAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default)
        {
            if (spec.Skip is not { } skip || spec.Take is not { } take)
                throw new InvalidOperationException("GetPagedAsync needs a specification that calls ApplyPaging.");

            var totalCount = await CountAsync(spec, ct);
            var items = await SpecificationEvaluator.Apply(_dbSet.AsNoTracking(), spec).ToListAsync(ct);

            return new PagedResult<TEntity>(items, skip / take + 1, take, totalCount);
        }

        public void Add(TEntity entity)
            => _dbSet.Add(entity);

        public void Update(TEntity entity)
            => _dbSet.Update(entity);

        public void Delete(TEntity entity)
            => _dbSet.Remove(entity);
    }
}
