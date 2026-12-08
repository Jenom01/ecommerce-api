namespace E_Commerce.Application.Products.Dtos;

public sealed record ProductDto(Guid Id, string Name, string Description, string PictureUrl,
    decimal Price, string ProductBrand, string ProductType);

public record ProductBrandDto(Guid Id, string Name);
public record ProductTypeDto(Guid Id, string Name);
