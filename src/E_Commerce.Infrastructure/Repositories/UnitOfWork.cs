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

    /// <summary>
    /// Saves all changes in one transaction. Two database failures are translated into domain exceptions, so
    /// callers can react to them without knowing about EF Core or SQL Server:
    /// <list type="bullet">
    /// <item>
    /// <description>
    /// A write that breaks a unique index becomes <see cref="UniqueConstraintViolationException"/>
    /// (for example, "the same order was already saved by another request"). SQL Server error 2601 is a
    /// duplicate in a unique index and 2627 is a duplicate in a unique constraint.
    /// </description>
    /// </item>
    /// <item>
    /// <description>
    /// A row that someone else changed after it was loaded becomes <see cref="ConcurrencyConflictException"/>
    /// (for example, two requests changing the same order at the same moment). Nothing is saved.
    /// </description>
    /// </item>
    /// </list>
    /// Every other database error keeps its own exception.
    /// </summary>
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException("The data was changed by someone else.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new UniqueConstraintViolationException("A unique index rejected the change.", ex);
        }
    }
}
