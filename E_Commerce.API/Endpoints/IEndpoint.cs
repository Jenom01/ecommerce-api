namespace E_Commerce.API.Endpoints
{
    /// <summary>A group of related routes that registers itself.</summary>
    internal interface IEndpoint
    {
        /// <summary>Maps this group's routes.</summary>
        /// <param name="app">The versioned route group to add them to.</param>
        void MapEndpoint(IEndpointRouteBuilder app);
    }
}
