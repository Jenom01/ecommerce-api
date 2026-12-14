using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Infrastructure.Repositories;

/// <summary>
/// Turns a specification into an <c>IQueryable</c>. Static: it keeps no state and only transforms its input.
/// It is in Infrastructure because it uses EF Core (<c>Include</c>); the specification itself does not.
/// </summary>
internal static class SpecificationEvaluator
{
    public static IQueryable<TEntity> Apply<TEntity, TKey>(IQueryable<TEntity> query,
        ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
    {
        query = ApplyCriteria(query, spec);
        query = spec.IncludePaths.Aggregate(query, (current, path) => current.Include(path));
        query = ApplyOrdering(query, spec);
        return ApplyPaging(query, spec);
    }

    public static IQueryable<TResult> ApplyProjected<TEntity, TKey, TResult>(IQueryable<TEntity> query,
        ISpecification<TEntity, TKey, TResult> spec) where TEntity : BaseEntity<TKey>
    {
        query = ApplyCriteria(query, spec);
        query = ApplyOrdering(query, spec);
        query = ApplyPaging(query, spec);
        return query.Select(spec.Selector);
    }

    // Public because the count query uses the criteria without ordering or paging.
    public static IQueryable<TEntity> ApplyCriteria<TEntity, TKey>(IQueryable<TEntity> query,
        ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
            => spec.Criteria.Aggregate(query, (current, criteria) => current.Where(criteria));

    // Id is always the last sort key. Without a unique final key, rows with equal values can swap between pages.
    private static IQueryable<TEntity> ApplyOrdering<TEntity, TKey>(IQueryable<TEntity> query,
        ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
    {
        if (spec.OrderExpressions.Count == 0)
            return IsPaged(spec) ? query.OrderBy(x => x.Id) : query;

        var ordered = spec.OrderExpressions[0].ApplyTo(query);

        foreach (var next in spec.OrderExpressions.Skip(1))
            ordered = next.ThenApplyTo(ordered);

        return ordered.ThenBy(x => x.Id);
    }

    private static IQueryable<TEntity> ApplyPaging<TEntity, TKey>(IQueryable<TEntity> query,
        ISpecification<TEntity, TKey> spec) where TEntity : BaseEntity<TKey>
    {
        if (spec.Skip is { } skip) query = query.Skip(skip);
        if (spec.Take is { } take) query = query.Take(take);
        return query;
    }

    private static bool IsPaged<TEntity, TKey>(ISpecification<TEntity, TKey> spec)
        where TEntity : BaseEntity<TKey>
            => spec.Skip.HasValue || spec.Take.HasValue;
}
