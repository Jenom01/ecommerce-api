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

        protected BaseSpecification() { }
        protected BaseSpecification(Expression<Func<TEntity, bool>> criteria) => AddCriteria(criteria);

        public IReadOnlyList<Expression<Func<TEntity, bool>>> Criteria => _criteria;
        public IReadOnlyList<string> IncludePaths => _includePaths;

        protected void AddCriteria(Expression<Func<TEntity, bool>> criteria) => _criteria.Add(criteria);

        protected IIncludeBuilder<TProperty> AddInclude<TProperty>(Expression<Func<TEntity, TProperty>> include)
            => new IncludeBuilder<TProperty>(
                new IncludeNode(_includePaths, IncludePathResolver.Resolve(include)));
    }
}
