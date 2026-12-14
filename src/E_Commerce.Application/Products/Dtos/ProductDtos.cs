namespace E_Commerce.Application.Products.Dtos;

/// <summary>
/// What the API returns for a product. Flat, with brand and type as names, so clients need no joins.
/// </summary>
public sealed record ProductDto(Guid Id, string Name, string Description, string PictureUrl,
    decimal Price, string ProductBrand, string ProductType);

/// <summary>
/// A brand as the API returns it.
/// </summary>
public record ProductBrandDto(Guid Id, string Name);
/// <summary>
/// A product type as the API returns it.
/// </summary>
public record ProductTypeDto(Guid Id, string Name);
