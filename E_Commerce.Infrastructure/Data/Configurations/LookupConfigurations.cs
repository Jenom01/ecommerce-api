using E_Commerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce.Infrastructure.Data.Configurations
{
    internal class ProductBrandConfiguration : IEntityTypeConfiguration<ProductBrand>
    {
        public void Configure(EntityTypeBuilder<ProductBrand> builder)
        {
            builder.Property(b => b.Name).HasMaxLength(ProductBrand.MaxNameLength);
            builder.HasIndex(b => b.Name).IsUnique().HasFilter("[IsDeleted] = 0");
        }
    }

    internal class ProductTypeConfiguration : IEntityTypeConfiguration<ProductType>
    {
        public void Configure(EntityTypeBuilder<ProductType> builder)
        {
            builder.Property(t => t.Name).HasMaxLength(ProductType.MaxNameLength);
            builder.HasIndex(t => t.Name).IsUnique().HasFilter("[IsDeleted] = 0");
        }
    }
}
