namespace E_Commerce.Application.Products;

/// <summary>What a client can ask for when listing products.</summary>
public sealed record ProductQuery(
    int PageNumber = 1,
    int PageSize = 5,
    Guid? BrandId = null,
    Guid? TypeId = null,
    string? Search = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    string? Sort = null);