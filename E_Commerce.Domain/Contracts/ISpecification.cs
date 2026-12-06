using E_Commerce.Domain.Common;
using System.Linq.Expressions;

namespace E_Commerce.Domain.Contracts
{
    public interface ISpecification<TEntity, TKey> where TEntity : BaseEntity<TKey>
    {
        IReadOnlyList<Expression<Func<TEntity, bool>>> Criteria { get; }
        IReadOnlyList<string> IncludePaths { get; }
        IReadOnlyList<OrderExpression<TEntity>> OrderExpressions { get; }
        int? Skip { get; }
        int? Take { get; }
    }

    public interface ISpecification<TEntity, TKey, TResult> : ISpecification<TEntity, TKey>
        where TEntity : BaseEntity<TKey>
    {
        Expression<Func<TEntity, TResult>> Selector { get; }
    }
}
