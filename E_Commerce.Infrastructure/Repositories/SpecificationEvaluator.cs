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
            query = spec.IncludePaths.Aggregate(query, (current, path) => current.Include(path));
            query = ApplyOrdering(query, spec);
            return query;
        }

        public static IQueryable<TEntity> ApplyCriteria<TEntity, TKey>(IQueryable<TEntity> query,
            ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
                => spec.Criteria.Aggregate(query, (current, criteria) => current.Where(criteria));

        private static IQueryable<TEntity> ApplyOrdering<TEntity, TKey>(IQueryable<TEntity> query,
            ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
        {
            if (spec.OrderExpressions.Count == 0)
                return query;

            var ordered = spec.OrderExpressions[0].ApplyTo(query);

            foreach (var next in spec.OrderExpressions.Skip(1))
                ordered = next.ThenApplyTo(ordered);

            return ordered.ThenBy(x => x.Id);
        }
    }
}
