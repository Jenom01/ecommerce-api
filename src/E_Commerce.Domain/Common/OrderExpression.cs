using System.Linq.Expressions;

namespace E_Commerce.Domain.Common;

/// <summary>
/// One ORDER BY key, such as "Price descending".
/// The key type changes per key (string for name, decimal for price), so a plain list could not hold
/// several keys. This class hides the key type so a specification can keep a list of them.
/// The constructor is private: only the nested <c>Typed</c> class can inherit from it.
/// </summary>
public abstract class OrderExpression<TEntity>
{
    private OrderExpression() { }

    public abstract IOrderedQueryable<TEntity> ApplyTo(IQueryable<TEntity> query);
    public abstract IOrderedQueryable<TEntity> ThenApplyTo(IOrderedQueryable<TEntity> query);

    /// <summary>
    /// The only way to build an ordering. The compiler infers the key type from the lambda.
    /// </summary>
    public static OrderExpression<TEntity> Create<TOrderKey>(
        Expression<Func<TEntity, TOrderKey>> keySelector, bool descending)
            => new Typed<TOrderKey>(keySelector, descending);

    private sealed class Typed<TOrderKey>(Expression<Func<TEntity, TOrderKey>> keySelector,
        bool descending) : OrderExpression<TEntity>
    {
        public override IOrderedQueryable<TEntity> ApplyTo(IQueryable<TEntity> query)
            => descending ? query.OrderByDescending(keySelector) : query.OrderBy(keySelector);

        public override IOrderedQueryable<TEntity> ThenApplyTo(IOrderedQueryable<TEntity> query)
            => descending ? query.ThenByDescending(keySelector) : query.ThenBy(keySelector);
    }
}
