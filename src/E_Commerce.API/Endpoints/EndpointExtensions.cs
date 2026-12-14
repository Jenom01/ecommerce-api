using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E_Commerce.API.Endpoints;

/// <summary>
/// Finds and maps endpoint classes, so adding a feature never means editing Program.cs.
/// </summary>
internal static class EndpointExtensions
{
    /// <summary>Registers every <see cref="IEndpoint"/> in this assembly.</summary>
    public static IServiceCollection AddEndpoints(this IServiceCollection services)
    {
        var descriptors = typeof(IEndpoint).Assembly.DefinedTypes
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                        && t.IsAssignableTo(typeof(IEndpoint)))
            .Select(t => ServiceDescriptor.Transient(typeof(IEndpoint), t));

        services.TryAddEnumerable(descriptors);
        return services;
    }

    /// <summary>Maps all registered endpoints under <c>/api/v1</c>.</summary>
    public static WebApplication MapEndpoints(this WebApplication app)
    {
        var versionSet = app.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).Build();

        var v1 = app.MapGroup("api/v{version:apiVersion}").WithApiVersionSet(versionSet);

        foreach (var endpoint in app.Services.GetServices<IEndpoint>())
            endpoint.MapEndpoint(v1);

        return app;
    }
}
