using System.Linq.Expressions;

namespace E_Commerce.Domain.Contracts
{
    public abstract class OrderExpression<TEntity>
    {
        private OrderExpression() { }

        public abstract IOrderedQueryable<TEntity> ApplyTo(IQueryable<TEntity> query);
        public abstract IOrderedQueryable<TEntity> ThenApplyTo(IOrderedQueryable<TEntity> query);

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
}
