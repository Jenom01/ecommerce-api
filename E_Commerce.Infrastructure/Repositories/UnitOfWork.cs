using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;
using E_Commerce.Infrastructure.Data;

namespace E_Commerce.Infrastructure.Repositories
{
    internal class UnitOfWork(StoreDbContext dbContext) : IUnitOfWork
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

        public Task<int> SaveChangesAsync(CancellationToken ct = default)
            => dbContext.SaveChangesAsync(ct);
    }
}
