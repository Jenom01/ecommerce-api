namespace E_Commerce.API.Filters;

/// <summary>
/// Adds <c>Cache-Control: no-store</c> so browsers and proxies never keep the response. Tokens,
/// profiles, addresses and baskets are personal; a shared or stolen browser cache must not hold them.
/// This is the opposite of the catalog policy, and it is a filter because it is one rule applied
/// to a whole group of routes.
/// </summary>
internal sealed class NoStoreEndpointFilter : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return next(context);
    }
}
