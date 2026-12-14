using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using System.Linq.Expressions;

namespace E_Commerce.Application.Common.Specifications;

/// <summary>
/// Base class for specifications. A subclass builds its query in its constructor by calling
/// the protected methods (criteria, includes, ordering, paging). Nothing reads the database here;
/// the repository runs the finished description. Internal: only Application's own specifications use it.
/// </summary>
internal abstract class BaseSpecification<TEntity, TKey> : ISpecification<TEntity, TKey>
    where TEntity : BaseEntity<TKey>
{
    private readonly List<Expression<Func<TEntity, bool>>> _criteria = [];
    private readonly List<string> _includePaths = [];
    private readonly List<OrderExpression<TEntity>> _orderExpressions = [];

    protected BaseSpecification() { }
    protected BaseSpecification(Expression<Func<TEntity, bool>> criteria) => AddCriteria(criteria);

    public IReadOnlyList<Expression<Func<TEntity, bool>>> Criteria => _criteria;
    public IReadOnlyList<string> IncludePaths => _includePaths;
    public IReadOnlyList<OrderExpression<TEntity>> OrderExpressions => _orderExpressions;
    public int? Skip { get; private set; }
    public int? Take { get; private set; }

    /// <summary>
    /// Adds a filter. Several filters are combined with AND.
    /// </summary>
    protected void AddCriteria(Expression<Func<TEntity, bool>> criteria) => _criteria.Add(criteria);

    protected IIncludeBuilder<TProperty> AddInclude<TProperty>(Expression<Func<TEntity, TProperty>> include)
        => new IncludeBuilder<TProperty>(
            new IncludeNode(_includePaths, IncludePathResolver.Resolve(include)));

    // Like LINQ, calling OrderBy again replaces the primary sort and drops earlier tie-breakers.
    protected void AddOrderBy<TOrderKey>(Expression<Func<TEntity, TOrderKey>> key)
        => ReplaceOrdering(OrderExpression<TEntity>.Create(key, descending: false));
    protected void AddOrderByDescending<TOrderKey>(Expression<Func<TEntity, TOrderKey>> key)
        => ReplaceOrdering(OrderExpression<TEntity>.Create(key, descending: true));
    protected void AddThenBy<TOrderKey>(Expression<Func<TEntity, TOrderKey>> key)
        => AddSecondary(OrderExpression<TEntity>.Create(key, descending: false));
    protected void AddThenByDescending<TOrderKey>(Expression<Func<TEntity, TOrderKey>> key)
        => AddSecondary(OrderExpression<TEntity>.Create(key, descending: true));

    /// <summary>
    /// Sets Skip and Take. Throws on invalid numbers, because the service validates user input first.
    /// </summary>
    protected void ApplyPaging(int pageNumber, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        Skip = checked((pageNumber - 1) * pageSize);
        Take = pageSize;
    }

    private void ReplaceOrdering(OrderExpression<TEntity> first)
    {
        _orderExpressions.Clear();
        _orderExpressions.Add(first);
    }

    private void AddSecondary(OrderExpression<TEntity> next)
    {
        if (_orderExpressions.Count == 0)
            throw new InvalidOperationException(
                "Call AddOrderBy/AddOrderByDescending before AddThenBy/AddThenByDescending.");
        _orderExpressions.Add(next);
    }
}

/// <summary>
/// Same as the base specification, plus a projection (the selector) that shapes the result.
/// </summary>
internal abstract class BaseSpecification<TEntity, TKey, TResult> : BaseSpecification<TEntity, TKey>,
    ISpecification<TEntity, TKey, TResult> where TEntity : BaseEntity<TKey>
{
    protected BaseSpecification(Expression<Func<TEntity, TResult>> selector)
        => Selector = selector;

    protected BaseSpecification(Expression<Func<TEntity, TResult>> selector,
        Expression<Func<TEntity, bool>> criteria) : base(criteria)
            => Selector = selector;

    public Expression<Func<TEntity, TResult>> Selector { get; }
}
