using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using E_Commerce.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Repositories;

/// <summary>
/// Hands out repositories that share one <c>DbContext</c> and saves them together.
/// Registered per request (scoped), like the context.
/// </summary>
internal sealed class UnitOfWork(StoreDbContext dbContext) : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = [];

    public IGenericRepository<TEntity, TKey> GetRepository<TEntity, TKey>()
        where TEntity : BaseEntity<TKey>
    {
        if (_repositories.TryGetValue(typeof(TEntity), out var existing))
            return (IGenericRepository<TEntity, TKey>)existing;

        var repository = new GenericRepository<TEntity, TKey>(dbContext);
        _repositories[typeof(TEntity)] = repository;
        return repository;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new UniqueConstraintViolationException("A unique index rejected the change.", ex);
        }
    }
}
