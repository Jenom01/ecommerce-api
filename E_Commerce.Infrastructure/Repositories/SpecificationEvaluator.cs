using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Repositories
{
    internal static class SpecificationEvaluator
    {
        public static IQueryable<TEntity> Apply<TEntity, TKey>(IQueryable<TEntity> query,
            ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
        {
            query = ApplyCriteria(query, spec);

            return spec.Includes.Aggregate(query, (current, include) =>
                current.Include(include));
        }

        public static IQueryable<TEntity> ApplyCriteria<TEntity, TKey>(IQueryable<TEntity> query,
            ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
                => spec.Criteria.Aggregate(query, (current, criteria) => current.Where(criteria));
    }
}
