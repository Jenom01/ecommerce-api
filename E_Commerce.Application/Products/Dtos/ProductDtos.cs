namespace E_Commerce.Application.Products.Dtos
{
    public class ProductDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = default!;
        public string Description { get; set; } = default!;
        public string PictureUrl { get; set; } = default!;
        public decimal Price { get; set; }
        public string ProductBrand { get; set; } = default!;
        public string ProductType { get; set; } = default!;
    }

    public record BrandDto(Guid Id, string Name);
    public record TypeDto(Guid Id, string Name);
}
