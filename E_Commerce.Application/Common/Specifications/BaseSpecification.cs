using E_Commerce.Domain.Common;
using E_Commerce.Domain.Contracts;
using System.Linq.Expressions;

namespace E_Commerce.Application.Common.Specifications
{
    public abstract class BaseSpecification<TEntity, TKey> : ISpecification<TEntity, TKey>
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

        protected void AddCriteria(Expression<Func<TEntity, bool>> criteria) => _criteria.Add(criteria);

        protected IIncludeBuilder<TProperty> AddInclude<TProperty>(Expression<Func<TEntity, TProperty>> include)
            => new IncludeBuilder<TProperty>(
                new IncludeNode(_includePaths, IncludePathResolver.Resolve(include)));

        // Like LINQ, calling OrderBy again replaces the primary sort and drops earlier tie-breakers.
        protected void AddOrderBy(Expression<Func<TEntity, object>> key)
            => ReplaceOrdering(OrderExpression<TEntity>.Create(key, descending: false));
        protected void AddOrderByDescending(Expression<Func<TEntity, object>> key)
            => ReplaceOrdering(OrderExpression<TEntity>.Create(key, descending: true));
        protected void AddThenBy(Expression<Func<TEntity, object>> key)
            => AddSecondary(OrderExpression<TEntity>.Create(key, descending: false));
        protected void AddThenByDescending(Expression<Func<TEntity, object>> key)
            => AddSecondary(OrderExpression<TEntity>.Create(key, descending: true));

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
}
