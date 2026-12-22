using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Repositories;

/// <summary>
/// The EF Core implementation of the generic repository. It does not build queries itself;
/// it asks <see cref="SpecificationEvaluator"/> to turn a specification into a query and runs it.
/// Internal: callers only know <c>IGenericRepository</c>.
/// </summary>
internal sealed class GenericRepository<TEntity, TKey>(StoreDbContext dbContext)
    : IGenericRepository<TEntity, TKey> where TEntity : BaseEntity<TKey>
{
    private readonly DbSet<TEntity> _dbSet = dbContext.Set<TEntity>();

    public async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken ct = default)
        => await _dbSet.FindAsync([id!], ct);

    public Task<TResult?> GetAsync<TResult>(
        ISpecification<TEntity, TKey, TResult> spec, CancellationToken ct = default)
            => SpecificationEvaluator.ApplyProjected(_dbSet, spec).FirstOrDefaultAsync(ct);

    // No AsNoTracking on purpose: the caller will change this entity and save it.
    public Task<TEntity?> GetEntityAsync(ISpecification<TEntity, TKey> spec, CancellationToken ct = default)
        => SpecificationEvaluator.Apply(_dbSet, spec).FirstOrDefaultAsync(ct);

    // AsNoTracking: read-only results need no change tracking, which is faster.
    public async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken ct = default)
        => await _dbSet.AsNoTracking().ToListAsync(ct);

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

    // Items and count use the same criteria, so TotalCount describes the filtered list. They run one after another
    // because one DbContext cannot run two queries at the same time.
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
