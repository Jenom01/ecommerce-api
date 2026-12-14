using System.Linq.Expressions;

namespace E_Commerce.Application.Common.Specifications;

/// <summary>
/// Adds <c>ThenInclude</c> in the style of EF Core, but produces string paths, so Domain needs no EF reference.
/// </summary>
internal static class IncludeBuilderExtensions
{
    // After a reference navigation:  AddInclude(o => o.Customer).ThenInclude(c => c.Address)
    public static IIncludeBuilder<TNext> ThenInclude<TPrevious, TNext>(
        this IIncludeBuilder<TPrevious> source, Expression<Func<TPrevious, TNext>> next)
            => new IncludeBuilder<TNext>(source.Node.Child(IncludePathResolver.Resolve(next)));

    // After a collection navigation:  AddInclude(o => o.Items).ThenInclude(i => i.Product)
    public static IIncludeBuilder<TNext> ThenInclude<TElement, TNext>(
        this IIncludeBuilder<IEnumerable<TElement>> source, Expression<Func<TElement, TNext>> next)
            => new IncludeBuilder<TNext>(source.Node.Child(IncludePathResolver.Resolve(next)));
}

/// <summary>
/// Turns an expression such as <c>p => p.Brand.Name</c> into the string "Brand.Name".
/// </summary>
internal static class IncludePathResolver
{
    // p => p.Brand           -> "Brand"
    // p => p.Brand.Address   -> "Brand.Address"
    public static string Resolve(LambdaExpression expression)
    {
        var segments = new Stack<string>();
        var current = expression.Body;

        while (current is MemberExpression member)
        {
            segments.Push(member.Member.Name);
            current = member.Expression;
        }

        if (segments.Count == 0 || current is not ParameterExpression)
            throw new ArgumentException(
                "Include expression must be a navigation path such as p => p.Brand.", nameof(expression));

        return string.Join('.', segments);
    }
}
