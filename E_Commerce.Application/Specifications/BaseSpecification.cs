using E_Commerce.Domain.Contracts;
using E_Commerce.Domain.Entities;
using System.Linq.Expressions;

namespace E_Commerce.Application.Specifications
{
    public abstract class BaseSpecification<TEntity, TKey> : ISpecification<TEntity, TKey>
        where TEntity : BaseEntity<TKey>
    {
        private readonly List<Expression<Func<TEntity, object>>> _includes = [];
        protected BaseSpecification(Expression<Func<TEntity, bool>>? criteria = null) => Criteria = criteria;

        public Expression<Func<TEntity, bool>>? Criteria { get; }
        public IReadOnlyList<Expression<Func<TEntity, object>>> Includes => _includes;

        protected void AddInclude(Expression<Func<TEntity, object>> include)
            => _includes.Add(include);
    }
}
