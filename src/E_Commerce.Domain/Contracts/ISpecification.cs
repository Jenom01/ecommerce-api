using E_Commerce.Domain.Common;
using System.Linq.Expressions;

namespace E_Commerce.Domain.Contracts;

/// <summary>
/// A query described as data: filters, includes, ordering and paging.
/// It keeps query rules in small classes, out of the services and out of the repository,
/// and lets one generic repository run any of them.
/// </summary>
public interface ISpecification<TEntity, TKey> where TEntity : BaseEntity<TKey>
{
    /// <summary>
    /// WHERE conditions. They are combined with AND.
    /// </summary>
    IReadOnlyList<Expression<Func<TEntity, bool>>> Criteria { get; }
    /// <summary>
    /// Related data to load, such as "Brand".
    /// </summary>
    IReadOnlyList<string> IncludePaths { get; }
    /// <summary>
    /// ORDER BY keys, in priority order.
    /// </summary>
    IReadOnlyList<OrderExpression<TEntity>> OrderExpressions { get; }
    /// <summary>
    /// Rows to skip. Null means no paging.
    /// </summary>
    int? Skip { get; }
    /// <summary>
    /// Rows to return. Null means no paging.
    /// </summary>
    int? Take { get; }
}

/// <summary>
/// A specification that also projects the entity into another shape (usually a DTO).
/// The database then reads only the needed columns and nothing is tracked.
/// </summary>
public interface ISpecification<TEntity, TKey, TResult> : ISpecification<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
{
    /// <summary>
    /// The projection, translated to SQL SELECT.
    /// </summary>
    Expression<Func<TEntity, TResult>> Selector { get; }
}
