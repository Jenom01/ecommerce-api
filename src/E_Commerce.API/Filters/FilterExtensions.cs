namespace E_Commerce.API.Filters;

/// <summary>
/// Short names for applying the filters, so an endpoint reads <c>.WithValidation&lt;LoginRequest&gt;()</c>.
/// </summary>
internal static class FilterExtensions
{
    /// <summary>
    /// Validates the <typeparamref name="TRequest"/> body of this route.
    /// </summary>
    public static RouteHandlerBuilder WithValidation<TRequest>(this RouteHandlerBuilder builder)
        where TRequest : class
            => builder.AddEndpointFilter<ValidationEndpointFilter<TRequest>>();

    /// <summary>
    /// Marks every response of the route or group as not cacheable by clients.
    /// </summary>
    public static TBuilder NoStore<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
            => builder.AddEndpointFilter<TBuilder, NoStoreEndpointFilter>();
}
