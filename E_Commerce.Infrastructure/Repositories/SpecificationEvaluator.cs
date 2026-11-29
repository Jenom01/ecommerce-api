using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Repositories
{
    internal static class SpecificationEvaluator
    {
        public static IQueryable<TEntity> Apply<TEntity, TKey>(IQueryable<TEntity> query,
            ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
        {
            if (spec.Criteria is not null)
                query = query.Where(spec.Criteria);

            return spec.Includes.Aggregate(query, (current, include) =>
                current.Include(include));
        }
    }
}
